/* =============================================================================
   AGENDA - FUTURO (fuera del alcance de las 14 semanas)

   Contiene lo que se retiró en 002_ajusta_alcance.sql: servicios con duración,
   horarios y bloqueos de doctores, citas con bloques y sus procedimientos.
   NO se ejecuta como parte de la entrega actual.

   Para reincorporarla en una fase posterior:
   1. Ejecutar este script (crea el esquema agenda).
   2. Restaurar los vínculos que 002 quitó:
        ALTER TABLE hc.Atencion ADD id_cita BIGINT NULL
            CONSTRAINT FK_Atencion_Cita REFERENCES agenda.Cita (id_cita);
        CREATE UNIQUE INDEX UX_Atencion_Cita ON hc.Atencion (id_cita) WHERE id_cita IS NOT NULL;
        ALTER TABLE cobro.Pago ADD id_cita BIGINT NULL
            CONSTRAINT FK_Pago_Cita REFERENCES agenda.Cita (id_cita);
        -- y volver a permitir los orígenes CITA / SIN_CITA en CK_Atencion_origen
   3. Revisar sp_RegistrarPagoCita (al final, comentado) contra el modelo de cobros vigente.
   4. Definir la política de reembolso y el parámetro PLAZO_PAGO_HORAS.

   Doctor y DoctorEspecialidad viven ahora en seg; Especialidad en cfg.
   ============================================================================= */
USE AmediccalDB;
GO

IF SCHEMA_ID(N'agenda') IS NULL EXEC(N'CREATE SCHEMA agenda');
GO

INSERT cfg.Parametro (clave, valor, descripcion) VALUES
 ('BLOQUE_MINUTOS',   '15', N'Granularidad de la agenda en minutos. No cambiar con citas existentes.'),
 ('PLAZO_PAGO_HORAS', NULL, N'PENDIENTE DE DEFINIR. Horas máximas para pagar antes de liberar el cupo. NULL = no se libera.');
GO

-- Servicio = proceso o procedimiento. Define duración y tarifa de la cita.
CREATE TABLE agenda.Servicio (
    id_servicio     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicio PRIMARY KEY,
    id_especialidad SMALLINT      NOT NULL CONSTRAINT FK_Servicio_Especialidad REFERENCES cfg.Especialidad (id_especialidad),
    nombre          NVARCHAR(120) NOT NULL,
    duracion_min    SMALLINT      NOT NULL CONSTRAINT CK_Servicio_duracion CHECK (duracion_min BETWEEN 5 AND 480),
    tarifa          DECIMAL(10,2) NOT NULL CONSTRAINT CK_Servicio_tarifa CHECK (tarifa >= 0),
    activo          BIT           NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Servicio_nombre UNIQUE (id_especialidad, nombre)
);

-- Horario semanal. dia_semana: 1 = lunes ... 7 = domingo
CREATE TABLE agenda.HorarioDoctor (
    id_horario    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HorarioDoctor PRIMARY KEY,
    id_doctor     INT     NOT NULL CONSTRAINT FK_Horario_Doctor REFERENCES seg.Doctor (id_doctor),
    dia_semana    TINYINT NOT NULL CONSTRAINT CK_Horario_dia CHECK (dia_semana BETWEEN 1 AND 7),
    hora_inicio   TIME(0) NOT NULL,
    hora_fin      TIME(0) NOT NULL,
    vigente_desde DATE    NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    vigente_hasta DATE    NULL,
    CONSTRAINT CK_Horario_horas    CHECK (hora_fin > hora_inicio),
    CONSTRAINT CK_Horario_vigencia CHECK (vigente_hasta IS NULL OR vigente_hasta >= vigente_desde)
);
GO

-- Impide que dos franjas del mismo doctor se traslapen el mismo día de la semana
CREATE TRIGGER agenda.TR_HorarioDoctor_NoTraslape
ON agenda.HorarioDoctor
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN agenda.HorarioDoctor AS h
          ON  h.id_doctor  = i.id_doctor
          AND h.dia_semana = i.dia_semana
          AND h.id_horario <> i.id_horario
          AND h.hora_inicio < i.hora_fin
          AND h.hora_fin    > i.hora_inicio
          AND h.vigente_desde <= ISNULL(i.vigente_hasta, '9999-12-31')
          AND ISNULL(h.vigente_hasta, '9999-12-31') >= i.vigente_desde)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50010, N'El horario se traslapa con otra franja del mismo doctor.', 1;
    END
END;
GO

CREATE TABLE agenda.BloqueoAgenda (
    id_bloqueo INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BloqueoAgenda PRIMARY KEY,
    id_doctor  INT           NOT NULL CONSTRAINT FK_Bloqueo_Doctor REFERENCES seg.Doctor (id_doctor),
    inicio     DATETIME2(0)  NOT NULL,
    fin        DATETIME2(0)  NOT NULL,
    motivo     NVARCHAR(200) NULL,
    creado_por INT           NOT NULL CONSTRAINT FK_Bloqueo_Usuario REFERENCES seg.Usuario (id_usuario),
    CONSTRAINT CK_Bloqueo_rango CHECK (fin > inicio)
);

CREATE TABLE agenda.Cita (
    id_cita            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cita PRIMARY KEY,
    id_paciente        INT           NOT NULL CONSTRAINT FK_Cita_Paciente REFERENCES pac.Paciente (id_paciente),
    id_doctor          INT           NOT NULL CONSTRAINT FK_Cita_Doctor   REFERENCES seg.Doctor (id_doctor),
    id_servicio        INT           NOT NULL CONSTRAINT FK_Cita_Servicio REFERENCES agenda.Servicio (id_servicio),
    fecha              DATE          NOT NULL,
    hora_inicio        TIME(0)       NOT NULL,
    hora_fin           TIME(0)       NOT NULL,                -- hora_inicio + bloques * BLOQUE_MINUTOS
    tarifa_aplicada    DECIMAL(10,2) NOT NULL,                -- tarifa del servicio al momento de agendar
    estado             VARCHAR(15)   NOT NULL DEFAULT 'PENDIENTE_PAGO'
        CONSTRAINT CK_Cita_estado CHECK (estado IN
            ('PENDIENTE_PAGO', 'CONFIRMADA', 'ATENDIDA', 'NO_ASISTIO', 'CANCELADA')),
    creada_por         INT           NOT NULL CONSTRAINT FK_Cita_Usuario REFERENCES seg.Usuario (id_usuario),
    creada_en          DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    cancelada_en       DATETIME2(0)  NULL,
    cancelada_por      INT           NULL CONSTRAINT FK_Cita_CanceladaPor REFERENCES seg.Usuario (id_usuario),
    motivo_cancelacion NVARCHAR(200) NULL,
    CONSTRAINT CK_Cita_horas CHECK (hora_fin > hora_inicio)
);

CREATE INDEX IX_Cita_Paciente ON agenda.Cita (id_paciente, fecha DESC);
CREATE INDEX IX_Cita_Doctor   ON agenda.Cita (id_doctor, fecha, estado);

-- Bloques de agenda ocupados. Existen solo para citas activas; al cancelar se eliminan.
-- La restricción UNIQUE garantiza que dos citas nunca ocupen el mismo bloque del mismo doctor.
CREATE TABLE agenda.CitaBloque (
    id_cita     BIGINT  NOT NULL CONSTRAINT FK_CitaBloque_Cita   REFERENCES agenda.Cita (id_cita),
    id_doctor   INT     NOT NULL CONSTRAINT FK_CitaBloque_Doctor REFERENCES seg.Doctor (id_doctor),
    fecha       DATE    NOT NULL,
    hora_bloque TIME(0) NOT NULL,
    CONSTRAINT PK_CitaBloque PRIMARY KEY (id_cita, hora_bloque),
    CONSTRAINT UQ_CitaBloque_Franja UNIQUE (id_doctor, fecha, hora_bloque)
);
GO

/* ---------------------------------------------------------------------------
   PROCEDIMIENTOS - Agenda
   --------------------------------------------------------------------------- */

-- Franjas disponibles de un doctor, en una fecha, para un servicio
CREATE PROCEDURE agenda.sp_ObtenerDisponibilidad
    @id_doctor   INT,
    @fecha       DATE,
    @id_servicio INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @bloque INT = (SELECT CAST(valor AS INT) FROM cfg.Parametro WHERE clave = 'BLOQUE_MINUTOS');
    DECLARE @dur    INT = (SELECT s.duracion_min
                             FROM agenda.Servicio AS s
                             JOIN seg.DoctorEspecialidad AS de
                               ON de.id_especialidad = s.id_especialidad AND de.id_doctor = @id_doctor
                            WHERE s.id_servicio = @id_servicio AND s.activo = 1);
    IF @dur IS NULL
        THROW 50001, N'Servicio inexistente, inactivo o no atendido por el doctor.', 1;

    DECLARE @n         INT     = (@dur + @bloque - 1) / @bloque;       -- bloques que ocupa la cita
    DECLARE @dow       TINYINT = (DATEDIFF(DAY, '19000101', @fecha) % 7) + 1;  -- 1900-01-01 fue lunes
    DECLARE @ahora     DATETIME2(0) = SYSDATETIME();

    ;WITH Franja AS (
        SELECT h.hora_inicio AS t, h.hora_fin
          FROM agenda.HorarioDoctor AS h
         WHERE h.id_doctor = @id_doctor
           AND h.dia_semana = @dow
           AND h.vigente_desde <= @fecha
           AND (h.vigente_hasta IS NULL OR h.vigente_hasta >= @fecha)
        UNION ALL
        SELECT DATEADD(MINUTE, @bloque, t), hora_fin
          FROM Franja
         WHERE DATEDIFF(MINUTE, t, hora_fin) > @bloque
    )
    SELECT f.t AS hora_inicio,
           DATEADD(MINUTE, @n * @bloque, f.t) AS hora_fin
      FROM Franja AS f
     CROSS APPLY (SELECT DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', f.t), CAST(@fecha AS DATETIME2(0))) AS ini) AS d
     WHERE DATEDIFF(MINUTE, f.t, f.hora_fin) >= @n * @bloque          -- la cita cabe en la franja
       AND d.ini > @ahora                                              -- solo futuro
       AND NOT EXISTS (SELECT 1 FROM agenda.CitaBloque AS cb
                        WHERE cb.id_doctor = @id_doctor AND cb.fecha = @fecha
                          AND cb.hora_bloque >= f.t
                          AND cb.hora_bloque <  DATEADD(MINUTE, @n * @bloque, f.t))
       AND NOT EXISTS (SELECT 1 FROM agenda.BloqueoAgenda AS b
                        WHERE b.id_doctor = @id_doctor
                          AND b.inicio < DATEADD(MINUTE, @n * @bloque, d.ini)
                          AND b.fin    > d.ini)
     ORDER BY f.t
    OPTION (MAXRECURSION 200);
END;
GO

-- Agenda una cita en estado PENDIENTE_PAGO y reserva sus bloques
CREATE PROCEDURE agenda.sp_AgendarCita
    @id_paciente INT,
    @id_doctor   INT,
    @id_servicio INT,
    @fecha       DATE,
    @hora_inicio TIME(0),
    @creada_por  INT,
    @id_cita     BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @bloque INT = (SELECT CAST(valor AS INT) FROM cfg.Parametro WHERE clave = 'BLOQUE_MINUTOS');
    DECLARE @dur INT, @tarifa DECIMAL(10,2), @esp SMALLINT;

    SELECT @dur = duracion_min, @tarifa = tarifa, @esp = id_especialidad
      FROM agenda.Servicio
     WHERE id_servicio = @id_servicio AND activo = 1;

    IF @dur IS NULL
        THROW 50001, N'Servicio inexistente o inactivo.', 1;
    IF NOT EXISTS (SELECT 1 FROM seg.Doctor WHERE id_doctor = @id_doctor AND activo = 1)
        THROW 50002, N'Doctor inexistente o inactivo.', 1;
    IF NOT EXISTS (SELECT 1 FROM seg.DoctorEspecialidad
                    WHERE id_doctor = @id_doctor AND id_especialidad = @esp)
        THROW 50003, N'El doctor no atiende la especialidad de este servicio.', 1;
    IF NOT EXISTS (SELECT 1 FROM pac.Paciente WHERE id_paciente = @id_paciente AND activo = 1)
        THROW 50004, N'Paciente inexistente o inactivo.', 1;

    DECLARE @n INT = (@dur + @bloque - 1) / @bloque;
    IF DATEDIFF(MINUTE, '00:00', @hora_inicio) % @bloque <> 0
        THROW 50005, N'La hora de inicio no está alineada con los bloques de la agenda.', 1;
    IF DATEDIFF(MINUTE, '00:00', @hora_inicio) + @n * @bloque >= 1440
        THROW 50005, N'La cita no puede terminar después de las 24:00.', 1;

    DECLARE @hora_fin TIME(0) = DATEADD(MINUTE, @n * @bloque, @hora_inicio);
    DECLARE @ini DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, '00:00', @hora_inicio), CAST(@fecha AS DATETIME2(0)));
    DECLARE @fin DATETIME2(0) = DATEADD(MINUTE, @n * @bloque, @ini);
    DECLARE @dow TINYINT = (DATEDIFF(DAY, '19000101', @fecha) % 7) + 1;

    IF @ini <= SYSDATETIME()
        THROW 50006, N'No se puede agendar en el pasado.', 1;

    IF NOT EXISTS (SELECT 1 FROM agenda.HorarioDoctor AS h
                    WHERE h.id_doctor = @id_doctor AND h.dia_semana = @dow
                      AND h.vigente_desde <= @fecha
                      AND (h.vigente_hasta IS NULL OR h.vigente_hasta >= @fecha)
                      AND h.hora_inicio <= @hora_inicio AND h.hora_fin >= @hora_fin)
        THROW 50007, N'El doctor no atiende en ese día u hora.', 1;

    IF EXISTS (SELECT 1 FROM agenda.BloqueoAgenda AS b
                WHERE b.id_doctor = @id_doctor AND b.inicio < @fin AND b.fin > @ini)
        THROW 50008, N'El doctor tiene la agenda bloqueada en ese horario.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT agenda.Cita (id_paciente, id_doctor, id_servicio, fecha, hora_inicio, hora_fin,
                            tarifa_aplicada, estado, creada_por)
        VALUES (@id_paciente, @id_doctor, @id_servicio, @fecha, @hora_inicio, @hora_fin,
                @tarifa, 'PENDIENTE_PAGO', @creada_por);

        SET @id_cita = SCOPE_IDENTITY();

        ;WITH N AS (
            SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS i
              FROM sys.all_objects
        )
        INSERT agenda.CitaBloque (id_cita, id_doctor, fecha, hora_bloque)
        SELECT @id_cita, @id_doctor, @fecha, DATEADD(MINUTE, i * @bloque, @hora_inicio)
          FROM N;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50009, N'La franja ya no está disponible. Elija otro horario.', 1;
        THROW;
    END CATCH
END;
GO

-- Cancela una cita y libera sus bloques
CREATE PROCEDURE agenda.sp_CancelarCita
    @id_cita BIGINT,
    @id_usuario INT,
    @motivo  NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE agenda.Cita
       SET estado = 'CANCELADA', cancelada_en = SYSDATETIME(),
           cancelada_por = @id_usuario, motivo_cancelacion = @motivo
     WHERE id_cita = @id_cita AND estado IN ('PENDIENTE_PAGO', 'CONFIRMADA');

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50020, N'La cita no existe o su estado no permite cancelarla.', 1;
    END

    DELETE FROM agenda.CitaBloque WHERE id_cita = @id_cita;

    -- PUNTO DE EXTENSIÓN: política de reembolso (pendiente de definir).
    -- Aquí se aplicará la regla sobre los pagos VALIDADOS de la cita.

    COMMIT TRANSACTION;
END;
GO

-- Cancela citas sin pago vencidas. Inactivo mientras PLAZO_PAGO_HORAS sea NULL.
CREATE PROCEDURE agenda.sp_LiberarCitasVencidas
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @plazo INT = (SELECT TRY_CAST(valor AS INT) FROM cfg.Parametro WHERE clave = 'PLAZO_PAGO_HORAS');
    IF @plazo IS NULL RETURN;

    BEGIN TRANSACTION;

    DECLARE @vencidas TABLE (id_cita BIGINT PRIMARY KEY);

    UPDATE c
       SET estado = 'CANCELADA', cancelada_en = SYSDATETIME(),
           motivo_cancelacion = N'Pago no recibido dentro del plazo'
    OUTPUT inserted.id_cita INTO @vencidas
      FROM agenda.Cita AS c
     WHERE c.estado = 'PENDIENTE_PAGO'
       AND c.creada_en < DATEADD(HOUR, -@plazo, SYSDATETIME())
       AND NOT EXISTS (SELECT 1 FROM cobro.Pago AS p
                        WHERE p.id_cita = c.id_cita AND p.estado = 'POR_VALIDAR');

    DELETE cb FROM agenda.CitaBloque AS cb JOIN @vencidas AS v ON v.id_cita = cb.id_cita;

    COMMIT TRANSACTION;
END;
GO

/* ---------------------------------------------------------------------------
   Procedimiento de pago de cita (versión original, para revisar al reincorporar)
   Depende de cobro.Pago.id_cita e id_servicio, que 002 eliminó.
   ---------------------------------------------------------------------------

-- CU-06: registra el pago de una cita (queda POR_VALIDAR)
CREATE PROCEDURE cobro.sp_RegistrarPagoCita
    @id_cita          BIGINT,
    @metodo           VARCHAR(13),
    @referencia       NVARCHAR(60)  = NULL,
    @comprobante_ruta NVARCHAR(300) = NULL,
    @registrado_por   INT,
    @id_pago          INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @id_paciente INT, @id_servicio INT, @monto DECIMAL(10,2);

    SELECT @id_paciente = id_paciente, @id_servicio = id_servicio, @monto = tarifa_aplicada
      FROM agenda.Cita
     WHERE id_cita = @id_cita AND estado = 'PENDIENTE_PAGO';

    IF @id_paciente IS NULL
        THROW 50030, N'La cita no existe o no está pendiente de pago.', 1;
    IF EXISTS (SELECT 1 FROM cobro.Pago WHERE id_cita = @id_cita AND estado = 'POR_VALIDAR')
        THROW 50031, N'La cita ya tiene un pago por validar.', 1;

    BEGIN TRY
        INSERT cobro.Pago (id_paciente, id_servicio, id_cita, monto, metodo, referencia,
                           comprobante_ruta, registrado_por)
        VALUES (@id_paciente, @id_servicio, @id_cita, @monto, @metodo, @referencia,
                @comprobante_ruta, @registrado_por);
        SET @id_pago = SCOPE_IDENTITY();
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50032, N'Esa referencia de pago ya fue registrada.', 1;
        THROW;
    END CATCH
END;
--------------------------------------------------------------------------- */
