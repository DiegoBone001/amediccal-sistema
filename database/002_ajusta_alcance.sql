/* =============================================================================
   002 - AJUSTE DE ALCANCE
   Se ejecuta DESPUÉS de 001_schema.sql, sobre una base sin datos de agenda,
   pagos ni usuarios con rol PACIENTE (el script se detiene si los encuentra).

   Cambios
   1. Se elimina el rol PACIENTE: el paciente no usa el sistema, lo usa el
      personal. Roles finales: ADMIN, ADMISION, ENFERMERIA, DOCTOR, COBROS.
   2. La agenda (citas, horarios, bloqueos, servicios) sale del alcance y se
      guarda en database/futuro/agenda_futuro.sql.
   3. Doctor y DoctorEspecialidad pasan a seg; Especialidad pasa a cfg.
   4. hc.Atencion deja de depender de la cita.
   5. Cobros: el pago anticipado es un tipo de cobro (ANTICIPADO / ATENCION),
      con métodos EFECTIVO, TRANSFERENCIA, DEPOSITO y TARJETA, tarifa de
      consulta por franja horaria, conceptos de cobro y cargos por atención.
      El pago anticipado lo registra admisión; el cobro de la atención, cobros.

   Ejecución: SSMS o Azure Data Studio. En sqlcmd use la opción -b para que se
   detenga ante errores. Haga una copia de la base antes de ejecutarlo.
   ============================================================================= */
USE AmediccalDB;
GO

/* ---------------------------------------------------------------------------
   0. GUARDA: si hay datos que se perderían, el script no ejecuta nada más
   --------------------------------------------------------------------------- */
IF EXISTS (SELECT 1 FROM agenda.Cita)
   OR EXISTS (SELECT 1 FROM agenda.Servicio)
   OR EXISTS (SELECT 1 FROM agenda.HorarioDoctor)
   OR EXISTS (SELECT 1 FROM agenda.BloqueoAgenda)
   OR EXISTS (SELECT 1 FROM cobro.Pago)
   OR EXISTS (SELECT 1 FROM seg.Usuario WHERE id_rol = 6)
BEGIN
    RAISERROR(N'002 cancelado: hay datos en agenda, pagos o usuarios PACIENTE. Respalde o migre esos datos y vuelva a ejecutar.', 16, 1);
    SET NOEXEC ON;   -- el resto del script se compila pero no se ejecuta
END
GO

/* ---------------------------------------------------------------------------
   1. SEG - Roles
   --------------------------------------------------------------------------- */
UPDATE seg.Rol SET descripcion = N'Administración del sistema: usuarios, roles, doctores y catálogos'
 WHERE id_rol = 1;
UPDATE seg.Rol SET nombre = 'ADMISION',
                   descripcion = N'Admisión: registro de pacientes, consentimiento, apertura de atención y pago anticipado'
 WHERE id_rol = 2;
UPDATE seg.Rol SET descripcion = N'Preparación del paciente: registro de constantes vitales'
 WHERE id_rol = 3;
UPDATE seg.Rol SET descripcion = N'Atención médica: historia clínica, evolución, prescripciones y cargos de la atención'
 WHERE id_rol = 4;
UPDATE seg.Rol SET nombre = 'COBROS',
                   descripcion = N'Cobros: cobro de la atención, anulaciones y reportes'
 WHERE id_rol = 5;
DELETE FROM seg.Rol WHERE id_rol = 6;   -- PACIENTE
GO

/* ---------------------------------------------------------------------------
   2. PAC - Se quita la cuenta de portal del paciente
   --------------------------------------------------------------------------- */
DROP INDEX UX_Paciente_usuario ON pac.Paciente;
ALTER TABLE pac.Paciente DROP CONSTRAINT FK_Paciente_Usuario;
ALTER TABLE pac.Paciente DROP COLUMN id_usuario;
GO

/* ---------------------------------------------------------------------------
   3. HC - La atención ya no depende de la cita
   --------------------------------------------------------------------------- */
DROP INDEX UX_Atencion_Cita ON hc.Atencion;
ALTER TABLE hc.Atencion DROP CONSTRAINT FK_Atencion_Cita;
ALTER TABLE hc.Atencion DROP COLUMN id_cita;

ALTER TABLE hc.Atencion DROP CONSTRAINT CK_Atencion_origen;
UPDATE hc.Atencion SET origen = 'CONSULTA' WHERE origen IN ('CITA', 'SIN_CITA');
ALTER TABLE hc.Atencion ADD CONSTRAINT CK_Atencion_origen
    CHECK (origen IN ('EMERGENCIA', 'CONSULTA'));
GO

/* ---------------------------------------------------------------------------
   4. AGENDA - Se retira del alcance
   --------------------------------------------------------------------------- */
DROP PROCEDURE IF EXISTS agenda.sp_ObtenerDisponibilidad;
DROP PROCEDURE IF EXISTS agenda.sp_AgendarCita;
DROP PROCEDURE IF EXISTS agenda.sp_CancelarCita;
DROP PROCEDURE IF EXISTS agenda.sp_LiberarCitasVencidas;
DROP PROCEDURE IF EXISTS cobro.sp_RegistrarPagoCita;
DROP PROCEDURE IF EXISTS cobro.sp_ValidarPago;

-- Pago y Recibo referenciaban cita y servicio: se recrean más abajo
DROP TABLE IF EXISTS cobro.Recibo;
DROP TABLE IF EXISTS cobro.Pago;

DROP TABLE IF EXISTS agenda.CitaBloque;
DROP TABLE IF EXISTS agenda.Cita;
DROP TABLE IF EXISTS agenda.BloqueoAgenda;
DROP TABLE IF EXISTS agenda.HorarioDoctor;   -- elimina también su trigger
DROP TABLE IF EXISTS agenda.Servicio;

-- Doctor y especialidades se conservan (con sus datos) en otros esquemas
ALTER SCHEMA seg TRANSFER agenda.DoctorEspecialidad;
ALTER SCHEMA seg TRANSFER agenda.Doctor;
ALTER SCHEMA cfg TRANSFER agenda.Especialidad;

DROP SCHEMA agenda;

-- Parámetros que solo usaba la agenda (se restauran en agenda_futuro.sql)
DELETE FROM cfg.Parametro WHERE clave IN ('BLOQUE_MINUTOS', 'PLAZO_PAGO_HORAS');
GO

/* ---------------------------------------------------------------------------
   5. COBRO - Pago (anticipado o de la atención), recibos, tarifas y cargos
   --------------------------------------------------------------------------- */
CREATE TABLE cobro.Pago (
    id_pago            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pago PRIMARY KEY,
    id_paciente        INT           NOT NULL CONSTRAINT FK_Pago_Paciente REFERENCES pac.Paciente (id_paciente),
    tipo               VARCHAR(10)   NOT NULL
        CONSTRAINT CK_Pago_tipo CHECK (tipo IN ('ANTICIPADO', 'ATENCION')),
    id_especialidad    SMALLINT      NULL CONSTRAINT FK_Pago_Especialidad REFERENCES cfg.Especialidad (id_especialidad),
    id_atencion        BIGINT        NULL CONSTRAINT FK_Pago_Atencion REFERENCES hc.Atencion (id_atencion),
    monto              DECIMAL(10,2) NOT NULL CONSTRAINT CK_Pago_monto CHECK (monto > 0),
    metodo             VARCHAR(13)   NOT NULL
        CONSTRAINT CK_Pago_metodo CHECK (metodo IN ('EFECTIVO', 'TRANSFERENCIA', 'DEPOSITO', 'TARJETA')),
    referencia         NVARCHAR(60)  NULL,                   -- n.º de transferencia, depósito o voucher
    comprobante_ruta   NVARCHAR(300) NULL,
    estado             VARCHAR(9)    NOT NULL DEFAULT 'PAGADO'
        CONSTRAINT CK_Pago_estado CHECK (estado IN ('PAGADO', 'ATENDIDO', 'CANCELADO')),
    registrado_por     INT           NOT NULL CONSTRAINT FK_Pago_Registra REFERENCES seg.Usuario (id_usuario),
    registrado_en      DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    atendido_en        DATETIME2(0)  NULL,
    cancelado_por      INT           NULL CONSTRAINT FK_Pago_Cancela REFERENCES seg.Usuario (id_usuario),
    cancelado_en       DATETIME2(0)  NULL,
    motivo_cancelacion NVARCHAR(200) NULL,
    CONSTRAINT CK_Pago_referencia CHECK (metodo = 'EFECTIVO' OR referencia IS NOT NULL),
    -- El anticipado se asocia a una especialidad; el cobro de atención, a la atención
    CONSTRAINT CK_Pago_asociacion CHECK (
        (tipo = 'ANTICIPADO' AND id_especialidad IS NOT NULL) OR
        (tipo = 'ATENCION'   AND id_atencion     IS NOT NULL)),
    CONSTRAINT CK_Pago_atendido CHECK (estado <> 'ATENDIDO' OR id_atencion IS NOT NULL),
    CONSTRAINT CK_Pago_cancelacion CHECK (
        (estado = 'CANCELADO' AND cancelado_por IS NOT NULL AND cancelado_en IS NOT NULL) OR
        (estado <> 'CANCELADO' AND cancelado_por IS NULL AND cancelado_en IS NULL))
);

-- Una misma referencia no puede registrarse dos veces (salvo pagos cancelados)
CREATE UNIQUE INDEX UX_Pago_Referencia
    ON cobro.Pago (metodo, referencia)
    WHERE referencia IS NOT NULL AND estado <> 'CANCELADO';
CREATE INDEX IX_Pago_Paciente ON cobro.Pago (id_paciente, registrado_en DESC);
CREATE INDEX IX_Pago_Reporte  ON cobro.Pago (registrado_en, tipo, metodo, estado);

CREATE TABLE cobro.Recibo (
    id_recibo   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Recibo PRIMARY KEY,
    numero      BIGINT       NOT NULL CONSTRAINT DF_Recibo_numero DEFAULT (NEXT VALUE FOR cobro.SeqRecibo)
                             CONSTRAINT UQ_Recibo_numero UNIQUE,
    id_pago     INT          NOT NULL CONSTRAINT UQ_Recibo_pago UNIQUE
                             CONSTRAINT FK_Recibo_Pago REFERENCES cobro.Pago (id_pago),
    emitido_en  DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    emitido_por INT          NOT NULL CONSTRAINT FK_Recibo_Usuario REFERENCES seg.Usuario (id_usuario)
);

-- Tarifa de la consulta por franja horaria (p. ej. diurna, nocturna, fin de semana).
-- Si hora_fin < hora_inicio, la franja cruza la medianoche. La selección de la
-- tarifa aplicable la resuelve la aplicación.
CREATE TABLE cobro.TarifaConsulta (
    id_tarifa   SMALLINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TarifaConsulta PRIMARY KEY,
    nombre      NVARCHAR(60)  NOT NULL CONSTRAINT UQ_TarifaConsulta_nombre UNIQUE,
    dia_desde   TINYINT       NOT NULL CONSTRAINT CK_Tarifa_dia_desde CHECK (dia_desde BETWEEN 1 AND 7),  -- 1 = lunes
    dia_hasta   TINYINT       NOT NULL CONSTRAINT CK_Tarifa_dia_hasta CHECK (dia_hasta BETWEEN 1 AND 7),
    hora_inicio TIME(0)       NOT NULL,
    hora_fin    TIME(0)       NOT NULL,
    valor       DECIMAL(10,2) NOT NULL CONSTRAINT CK_Tarifa_valor CHECK (valor >= 0),
    activa      BIT           NOT NULL DEFAULT 1
);

-- Catálogo de conceptos que el doctor carga a la atención
CREATE TABLE cobro.ConceptoCobro (
    id_concepto INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConceptoCobro PRIMARY KEY,
    codigo      VARCHAR(20)   NOT NULL CONSTRAINT UQ_Concepto_codigo UNIQUE,
    nombre      NVARCHAR(150) NOT NULL,
    categoria   VARCHAR(13)   NOT NULL
        CONSTRAINT CK_Concepto_categoria CHECK (categoria IN
            ('PROCEDIMIENTO', 'MEDICAMENTO', 'INSUMO', 'EXAMEN', 'OTRO')),
    valor       DECIMAL(10,2) NOT NULL CONSTRAINT CK_Concepto_valor CHECK (valor >= 0),
    activo      BIT           NOT NULL DEFAULT 1
);

-- Cargos de una atención (lo que el doctor registra y cobros luego cobra)
CREATE TABLE cobro.CargoAtencion (
    id_cargo       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CargoAtencion PRIMARY KEY,
    id_atencion    BIGINT        NOT NULL CONSTRAINT FK_Cargo_Atencion REFERENCES hc.Atencion (id_atencion),
    id_concepto    INT           NOT NULL CONSTRAINT FK_Cargo_Concepto REFERENCES cobro.ConceptoCobro (id_concepto),
    cantidad       DECIMAL(8,2)  NOT NULL CONSTRAINT CK_Cargo_cantidad CHECK (cantidad > 0),
    valor_unitario DECIMAL(10,2) NOT NULL,                  -- valor del concepto al momento del cargo
    total          AS (CONVERT(DECIMAL(12,2), cantidad * valor_unitario)) PERSISTED,
    registrado_por INT           NOT NULL CONSTRAINT FK_Cargo_Usuario REFERENCES seg.Usuario (id_usuario),
    registrado_en  DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    anulado        BIT           NOT NULL DEFAULT 0
);
CREATE INDEX IX_Cargo_Atencion ON cobro.CargoAtencion (id_atencion);
GO

-- Reporte básico: cobros por día, tipo, método y estado
CREATE VIEW cobro.vw_ReporteCobros
AS
SELECT CAST(registrado_en AS DATE) AS fecha,
       tipo,
       metodo,
       estado,
       COUNT(*)   AS cantidad,
       SUM(monto) AS total
  FROM cobro.Pago
 GROUP BY CAST(registrado_en AS DATE), tipo, metodo, estado;
GO

/* ---------------------------------------------------------------------------
   6. COBRO - Procedimientos
   --------------------------------------------------------------------------- */

-- Pago anticipado: lo registra admisión (o el administrador). Emite el recibo.
CREATE PROCEDURE cobro.sp_RegistrarPagoAnticipado
    @id_paciente      INT,
    @id_especialidad  SMALLINT,
    @monto            DECIMAL(10,2),
    @metodo           VARCHAR(13),
    @referencia       NVARCHAR(60)  = NULL,
    @comprobante_ruta NVARCHAR(300) = NULL,
    @registrado_por   INT,
    @id_pago          INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM seg.Usuario AS u JOIN seg.Rol AS r ON r.id_rol = u.id_rol
                    WHERE u.id_usuario = @registrado_por AND u.activo = 1
                      AND r.nombre IN ('ADMISION', 'ADMIN'))
        THROW 50033, N'Solo admisión puede registrar un pago anticipado.', 1;
    IF NOT EXISTS (SELECT 1 FROM pac.Paciente WHERE id_paciente = @id_paciente AND activo = 1)
        THROW 50004, N'Paciente inexistente o inactivo.', 1;
    IF NOT EXISTS (SELECT 1 FROM cfg.Especialidad WHERE id_especialidad = @id_especialidad AND activa = 1)
        THROW 50034, N'Especialidad inexistente o inactiva.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT cobro.Pago (id_paciente, tipo, id_especialidad, monto, metodo, referencia,
                           comprobante_ruta, estado, registrado_por)
        VALUES (@id_paciente, 'ANTICIPADO', @id_especialidad, @monto, @metodo, @referencia,
                @comprobante_ruta, 'PAGADO', @registrado_por);
        SET @id_pago = SCOPE_IDENTITY();

        INSERT cobro.Recibo (id_pago, emitido_por) VALUES (@id_pago, @registrado_por);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50032, N'Esa referencia de pago ya fue registrada.', 1;
        THROW;
    END CATCH
END;
GO

-- Marca el pago anticipado como ATENDIDO al vincularlo con la atención del paciente
CREATE PROCEDURE cobro.sp_MarcarPagoAtendido
    @id_pago     INT,
    @id_atencion BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE p
       SET estado = 'ATENDIDO', id_atencion = @id_atencion, atendido_en = SYSDATETIME()
      FROM cobro.Pago AS p
      JOIN hc.Atencion AS a        ON a.id_atencion = @id_atencion
      JOIN hc.HistoriaClinica AS h ON h.id_historia = a.id_historia
                                  AND h.id_paciente = p.id_paciente   -- misma persona
     WHERE p.id_pago = @id_pago AND p.tipo = 'ANTICIPADO' AND p.estado = 'PAGADO';

    IF @@ROWCOUNT = 0
        THROW 50035, N'El pago no es un anticipado pendiente de atender o la atención es de otro paciente.', 1;
END;
GO

-- Cancela un pago que aún no fue atendido
CREATE PROCEDURE cobro.sp_CancelarPago
    @id_pago    INT,
    @id_usuario INT,
    @motivo     NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;

    IF @motivo IS NULL OR LTRIM(RTRIM(@motivo)) = N''
        THROW 50036, N'Debe indicar el motivo de la cancelación.', 1;

    UPDATE cobro.Pago
       SET estado = 'CANCELADO', cancelado_por = @id_usuario,
           cancelado_en = SYSDATETIME(), motivo_cancelacion = @motivo
     WHERE id_pago = @id_pago AND estado = 'PAGADO';

    IF @@ROWCOUNT = 0
        THROW 50037, N'El pago no existe o su estado no permite cancelarlo.', 1;

    -- PUNTO DE EXTENSIÓN: política de reembolso (pendiente de definir).
END;
GO

-- Cobro de la atención: suma los cargos vigentes. Lo registra cobros (o el administrador).
CREATE PROCEDURE cobro.sp_RegistrarCobroAtencion
    @id_atencion      BIGINT,
    @metodo           VARCHAR(13),
    @referencia       NVARCHAR(60)  = NULL,
    @comprobante_ruta NVARCHAR(300) = NULL,
    @registrado_por   INT,
    @id_pago          INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM seg.Usuario AS u JOIN seg.Rol AS r ON r.id_rol = u.id_rol
                    WHERE u.id_usuario = @registrado_por AND u.activo = 1
                      AND r.nombre IN ('COBROS', 'ADMIN'))
        THROW 50038, N'Solo cobros puede registrar el cobro de una atención.', 1;

    DECLARE @id_paciente INT, @monto DECIMAL(10,2);

    SELECT @id_paciente = h.id_paciente
      FROM hc.Atencion AS a JOIN hc.HistoriaClinica AS h ON h.id_historia = a.id_historia
     WHERE a.id_atencion = @id_atencion;
    IF @id_paciente IS NULL
        THROW 50039, N'La atención no existe.', 1;

    SELECT @monto = SUM(total) FROM cobro.CargoAtencion WHERE id_atencion = @id_atencion AND anulado = 0;
    IF @monto IS NULL OR @monto <= 0
        THROW 50042, N'La atención no tiene cargos para cobrar.', 1;

    IF EXISTS (SELECT 1 FROM cobro.Pago
                WHERE id_atencion = @id_atencion AND tipo = 'ATENCION' AND estado <> 'CANCELADO')
        THROW 50043, N'La atención ya tiene un cobro registrado.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT cobro.Pago (id_paciente, tipo, id_atencion, monto, metodo, referencia,
                           comprobante_ruta, estado, registrado_por)
        VALUES (@id_paciente, 'ATENCION', @id_atencion, @monto, @metodo, @referencia,
                @comprobante_ruta, 'PAGADO', @registrado_por);
        SET @id_pago = SCOPE_IDENTITY();

        INSERT cobro.Recibo (id_pago, emitido_por) VALUES (@id_pago, @registrado_por);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50032, N'Esa referencia de pago ya fue registrada.', 1;
        THROW;
    END CATCH
END;
GO

SET NOEXEC OFF;   -- restablece la ejecución normal (por si la guarda la había detenido)
GO
