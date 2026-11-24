/* =============================================================================
   AMEDICCAL CENTER - Sistema web de historia clínica y gestión administrativa
   Script de creación de la base de datos (SQL Server 2019 o superior)

   Decisiones de diseño
   - Historia clínica basada en el formulario 008 (emergencia) y la hoja de
     evolución y prescripciones.
   - Un doctor puede atender varias especialidades (DoctorEspecialidad).
   - La duración de una cita depende del servicio (procedimiento) a realizar:
     Servicio.duracion_min. La agenda se divide en bloques de BLOQUE_MINUTOS y
     cada cita ocupa N bloques (CitaBloque). El índice único
     (doctor, fecha, bloque) impide traslapes aunque dos usuarios agenden a la vez.
   - Validación de pagos manual. Política de reembolso y plazo de pago
     pendientes: quedan como parámetros / puntos de extensión.

   Esquemas: cfg (configuración), seg (seguridad), pac (pacientes),
             agenda, cobro, hc (historia clínica)
   ============================================================================= */

IF DB_ID(N'AmediccalDB') IS NULL
    CREATE DATABASE AmediccalDB COLLATE Modern_Spanish_CI_AI;  -- sin distinción de mayúsculas ni tildes
GO
USE AmediccalDB;
GO

/* ---------------------------------------------------------------------------
   ESQUEMAS
   --------------------------------------------------------------------------- */
IF SCHEMA_ID(N'cfg')    IS NULL EXEC(N'CREATE SCHEMA cfg');
IF SCHEMA_ID(N'seg')    IS NULL EXEC(N'CREATE SCHEMA seg');
IF SCHEMA_ID(N'pac')    IS NULL EXEC(N'CREATE SCHEMA pac');
IF SCHEMA_ID(N'agenda') IS NULL EXEC(N'CREATE SCHEMA agenda');
IF SCHEMA_ID(N'cobro')  IS NULL EXEC(N'CREATE SCHEMA cobro');
IF SCHEMA_ID(N'hc')     IS NULL EXEC(N'CREATE SCHEMA hc');
GO

/* ---------------------------------------------------------------------------
   CFG - Parámetros del sistema
   --------------------------------------------------------------------------- */
CREATE TABLE cfg.Parametro (
    clave       VARCHAR(50)    NOT NULL CONSTRAINT PK_Parametro PRIMARY KEY,
    valor       NVARCHAR(200)  NULL,
    descripcion NVARCHAR(300)  NOT NULL
);

INSERT cfg.Parametro (clave, valor, descripcion) VALUES
 ('BLOQUE_MINUTOS',       '15',  N'Granularidad de la agenda en minutos. No cambiar con citas existentes.'),
 ('PLAZO_PAGO_HORAS',     NULL,  N'PENDIENTE DE DEFINIR. Horas máximas para pagar antes de liberar el cupo. NULL = no se libera.'),
 ('ARCHIVO_PASIVO_ANIOS', '5',   N'Años sin atención para considerar una historia en archivo pasivo (verificar con el reglamento del MSP).');
GO

/* ---------------------------------------------------------------------------
   SEG - Usuarios, roles y auditoría
   --------------------------------------------------------------------------- */
CREATE TABLE seg.Rol (
    id_rol      TINYINT       NOT NULL CONSTRAINT PK_Rol PRIMARY KEY,
    nombre      VARCHAR(30)   NOT NULL CONSTRAINT UQ_Rol_nombre UNIQUE,
    descripcion NVARCHAR(200) NULL
);

INSERT seg.Rol (id_rol, nombre, descripcion) VALUES
 (1, 'ADMIN',      N'Administración del sistema: usuarios, catálogos, doctores y horarios'),
 (2, 'ATENCION',   N'Atención al cliente y admisión: pacientes, agenda y cobros'),
 (3, 'ENFERMERIA', N'Preparación del paciente: registro de constantes vitales'),
 (4, 'DOCTOR',     N'Atención médica: historia clínica, evolución y prescripciones'),
 (5, 'FINANCIERO', N'Validación de pagos y reportes de cobros'),
 (6, 'PACIENTE',   N'Portal del paciente: agendar y consultar sus citas');

CREATE TABLE seg.Usuario (
    id_usuario         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuario PRIMARY KEY,
    nombre_usuario     NVARCHAR(60)  NOT NULL CONSTRAINT UQ_Usuario_nombre UNIQUE,
    correo             NVARCHAR(120) NOT NULL CONSTRAINT UQ_Usuario_correo UNIQUE,
    clave_hash         NVARCHAR(255) NOT NULL,                -- solo hash con sal, nunca la clave
    id_rol             TINYINT       NOT NULL CONSTRAINT FK_Usuario_Rol REFERENCES seg.Rol (id_rol),
    debe_cambiar_clave BIT           NOT NULL DEFAULT 1,      -- primer ingreso con clave del recibo
    intentos_fallidos  TINYINT       NOT NULL DEFAULT 0,
    bloqueado_hasta    DATETIME2(0)  NULL,
    ultimo_acceso      DATETIME2(0)  NULL,
    activo             BIT           NOT NULL DEFAULT 1,
    creado_en          DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME()
);
GO

/* ---------------------------------------------------------------------------
   PAC - Pacientes
   --------------------------------------------------------------------------- */
CREATE TABLE pac.Paciente (
    id_paciente         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Paciente PRIMARY KEY,
    tipo_identificacion VARCHAR(10)   NOT NULL
        CONSTRAINT CK_Paciente_tipo_id CHECK (tipo_identificacion IN ('CEDULA', 'PASAPORTE', 'OTRO')),
    identificacion      NVARCHAR(20)  NOT NULL,
    apellidos           NVARCHAR(80)  NOT NULL,
    nombres             NVARCHAR(80)  NOT NULL,
    fecha_nacimiento    DATE          NOT NULL,
    sexo                CHAR(1)       NOT NULL CONSTRAINT CK_Paciente_sexo CHECK (sexo IN ('M', 'F')),
    tipo_sangre         VARCHAR(3)    NULL
        CONSTRAINT CK_Paciente_sangre CHECK (tipo_sangre IN ('A+','A-','B+','B-','AB+','AB-','O+','O-')),
    estado_civil        VARCHAR(15)   NULL,
    telefono            VARCHAR(20)   NULL,
    correo              NVARCHAR(120) NULL,
    direccion           NVARCHAR(200) NULL,
    id_usuario          INT           NULL CONSTRAINT FK_Paciente_Usuario REFERENCES seg.Usuario (id_usuario),
    activo              BIT           NOT NULL DEFAULT 1,
    creado_en           DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Paciente_identificacion UNIQUE (tipo_identificacion, identificacion)
);

-- Búsqueda rápida por apellidos y nombres (meta: encontrar un historial en menos de 1 minuto)
CREATE INDEX IX_Paciente_nombre ON pac.Paciente (apellidos, nombres);
-- Una cuenta de portal pertenece a un solo paciente
CREATE UNIQUE INDEX UX_Paciente_usuario ON pac.Paciente (id_usuario) WHERE id_usuario IS NOT NULL;

CREATE TABLE pac.ContactoPaciente (
    id_contacto           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ContactoPaciente PRIMARY KEY,
    id_paciente           INT           NOT NULL CONSTRAINT FK_Contacto_Paciente REFERENCES pac.Paciente (id_paciente),
    nombre_completo       NVARCHAR(150) NOT NULL,
    parentesco            NVARCHAR(40)  NULL,
    telefono              VARCHAR(20)   NOT NULL,
    es_representante_legal BIT          NOT NULL DEFAULT 0,
    es_contacto_emergencia BIT          NOT NULL DEFAULT 1
);

-- Consentimiento de tratamiento de datos (LOPDP, art. 8): libre, específico, informado e inequívoco
CREATE TABLE pac.Consentimiento (
    id_consentimiento INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Consentimiento PRIMARY KEY,
    id_paciente       INT           NOT NULL CONSTRAINT FK_Consent_Paciente REFERENCES pac.Paciente (id_paciente),
    finalidad         NVARCHAR(300) NOT NULL,
    version_texto     VARCHAR(20)   NOT NULL,                 -- versión del texto aceptado
    otorgado_por      VARCHAR(13)   NOT NULL
        CONSTRAINT CK_Consent_otorgante CHECK (otorgado_por IN ('PACIENTE', 'REPRESENTANTE')),
    id_contacto       INT           NULL CONSTRAINT FK_Consent_Contacto REFERENCES pac.ContactoPaciente (id_contacto),
    otorgado_en       DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    revocado_en       DATETIME2(0)  NULL,
    registrado_por    INT           NOT NULL CONSTRAINT FK_Consent_Usuario REFERENCES seg.Usuario (id_usuario),
    -- Si firma un representante debe constar quién es
    CONSTRAINT CK_Consent_representante CHECK (
        (otorgado_por = 'PACIENTE'      AND id_contacto IS NULL) OR
        (otorgado_por = 'REPRESENTANTE' AND id_contacto IS NOT NULL))
);
GO

/* ---------------------------------------------------------------------------
   SEG - Bitácora de auditoría (quién consulta o modifica cada historia)
   --------------------------------------------------------------------------- */
CREATE TABLE seg.Bitacora (
    id_bitacora BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bitacora PRIMARY KEY,
    id_usuario  INT          NULL CONSTRAINT FK_Bitacora_Usuario REFERENCES seg.Usuario (id_usuario),
    accion      VARCHAR(15)  NOT NULL
        CONSTRAINT CK_Bitacora_accion CHECK (accion IN
            ('LOGIN', 'LOGIN_FALLIDO', 'CONSULTA', 'CREACION', 'MODIFICACION', 'ANULACION')),
    entidad     VARCHAR(40)  NOT NULL,                        -- p. ej. 'hc.Atencion'
    id_entidad  BIGINT       NULL,
    id_paciente INT          NULL CONSTRAINT FK_Bitacora_Paciente REFERENCES pac.Paciente (id_paciente),
    detalle     NVARCHAR(500) NULL,
    ip_origen   VARCHAR(45)  NULL,
    fecha_hora  DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
);

CREATE INDEX IX_Bitacora_Paciente ON seg.Bitacora (id_paciente, fecha_hora DESC);
CREATE INDEX IX_Bitacora_Usuario  ON seg.Bitacora (id_usuario, fecha_hora DESC);
GO

/* ---------------------------------------------------------------------------
   AGENDA - Especialidades, servicios, doctores, horarios y citas
   --------------------------------------------------------------------------- */
CREATE TABLE agenda.Especialidad (
    id_especialidad SMALLINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Especialidad PRIMARY KEY,
    nombre          NVARCHAR(80) NOT NULL CONSTRAINT UQ_Especialidad_nombre UNIQUE,
    activa          BIT          NOT NULL DEFAULT 1
);

-- Servicio = proceso o procedimiento. Define duración y tarifa de la cita.
CREATE TABLE agenda.Servicio (
    id_servicio     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicio PRIMARY KEY,
    id_especialidad SMALLINT      NOT NULL CONSTRAINT FK_Servicio_Especialidad REFERENCES agenda.Especialidad (id_especialidad),
    nombre          NVARCHAR(120) NOT NULL,
    duracion_min    SMALLINT      NOT NULL CONSTRAINT CK_Servicio_duracion CHECK (duracion_min BETWEEN 5 AND 480),
    tarifa          DECIMAL(10,2) NOT NULL CONSTRAINT CK_Servicio_tarifa CHECK (tarifa >= 0),
    activo          BIT           NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Servicio_nombre UNIQUE (id_especialidad, nombre)
);

CREATE TABLE agenda.Doctor (
    id_doctor            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Doctor PRIMARY KEY,
    id_usuario           INT           NOT NULL CONSTRAINT UQ_Doctor_usuario UNIQUE
                                       CONSTRAINT FK_Doctor_Usuario REFERENCES seg.Usuario (id_usuario),
    identificacion       NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Doctor_identificacion UNIQUE,
    apellidos            NVARCHAR(80)  NOT NULL,
    nombres              NVARCHAR(80)  NOT NULL,
    registro_profesional NVARCHAR(30)  NULL,
    telefono             VARCHAR(20)   NULL,
    activo               BIT           NOT NULL DEFAULT 1
);

-- Un doctor puede atender varias especialidades
CREATE TABLE agenda.DoctorEspecialidad (
    id_doctor       INT      NOT NULL CONSTRAINT FK_DocEsp_Doctor REFERENCES agenda.Doctor (id_doctor),
    id_especialidad SMALLINT NOT NULL CONSTRAINT FK_DocEsp_Especialidad REFERENCES agenda.Especialidad (id_especialidad),
    CONSTRAINT PK_DoctorEspecialidad PRIMARY KEY (id_doctor, id_especialidad)
);

-- Horario semanal. dia_semana: 1 = lunes ... 7 = domingo
CREATE TABLE agenda.HorarioDoctor (
    id_horario    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HorarioDoctor PRIMARY KEY,
    id_doctor     INT     NOT NULL CONSTRAINT FK_Horario_Doctor REFERENCES agenda.Doctor (id_doctor),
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
    id_doctor  INT           NOT NULL CONSTRAINT FK_Bloqueo_Doctor REFERENCES agenda.Doctor (id_doctor),
    inicio     DATETIME2(0)  NOT NULL,
    fin        DATETIME2(0)  NOT NULL,
    motivo     NVARCHAR(200) NULL,
    creado_por INT           NOT NULL CONSTRAINT FK_Bloqueo_Usuario REFERENCES seg.Usuario (id_usuario),
    CONSTRAINT CK_Bloqueo_rango CHECK (fin > inicio)
);

CREATE TABLE agenda.Cita (
    id_cita            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cita PRIMARY KEY,
    id_paciente        INT           NOT NULL CONSTRAINT FK_Cita_Paciente REFERENCES pac.Paciente (id_paciente),
    id_doctor          INT           NOT NULL CONSTRAINT FK_Cita_Doctor   REFERENCES agenda.Doctor (id_doctor),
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
    id_doctor   INT     NOT NULL CONSTRAINT FK_CitaBloque_Doctor REFERENCES agenda.Doctor (id_doctor),
    fecha       DATE    NOT NULL,
    hora_bloque TIME(0) NOT NULL,
    CONSTRAINT PK_CitaBloque PRIMARY KEY (id_cita, hora_bloque),
    CONSTRAINT UQ_CitaBloque_Franja UNIQUE (id_doctor, fecha, hora_bloque)
);
GO

/* ---------------------------------------------------------------------------
   COBRO - Pagos y recibos (validación manual)
   --------------------------------------------------------------------------- */
CREATE SEQUENCE cobro.SeqRecibo AS BIGINT START WITH 1 INCREMENT BY 1;
GO

CREATE TABLE cobro.Pago (
    id_pago          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pago PRIMARY KEY,
    id_paciente      INT           NOT NULL CONSTRAINT FK_Pago_Paciente REFERENCES pac.Paciente (id_paciente),
    id_servicio      INT           NOT NULL CONSTRAINT FK_Pago_Servicio REFERENCES agenda.Servicio (id_servicio), -- todo cobro asociado a un servicio
    id_cita          BIGINT        NULL     CONSTRAINT FK_Pago_Cita     REFERENCES agenda.Cita (id_cita),     -- NULL: emergencia o atención sin cita
    monto            DECIMAL(10,2) NOT NULL CONSTRAINT CK_Pago_monto CHECK (monto > 0),
    metodo           VARCHAR(13)   NOT NULL CONSTRAINT CK_Pago_metodo CHECK (metodo IN ('TRANSFERENCIA', 'EFECTIVO')),
    referencia       NVARCHAR(60)  NULL,
    comprobante_ruta NVARCHAR(300) NULL,
    estado           VARCHAR(11)   NOT NULL DEFAULT 'POR_VALIDAR'
        CONSTRAINT CK_Pago_estado CHECK (estado IN ('POR_VALIDAR', 'VALIDADO', 'RECHAZADO')),
    registrado_por   INT           NOT NULL CONSTRAINT FK_Pago_Registra REFERENCES seg.Usuario (id_usuario),
    registrado_en    DATETIME2(0)  NOT NULL DEFAULT SYSDATETIME(),
    validado_por     INT           NULL CONSTRAINT FK_Pago_Valida REFERENCES seg.Usuario (id_usuario),
    validado_en      DATETIME2(0)  NULL,
    motivo_rechazo   NVARCHAR(200) NULL,
    CONSTRAINT CK_Pago_referencia CHECK (metodo = 'EFECTIVO' OR referencia IS NOT NULL),
    CONSTRAINT CK_Pago_validacion CHECK (
        (estado = 'POR_VALIDAR' AND validado_por IS NULL AND validado_en IS NULL) OR
        (estado IN ('VALIDADO', 'RECHAZADO') AND validado_por IS NOT NULL AND validado_en IS NOT NULL))
);

-- Una misma referencia de transferencia no puede registrarse dos veces (salvo pagos rechazados)
CREATE UNIQUE INDEX UX_Pago_Referencia
    ON cobro.Pago (metodo, referencia)
    WHERE referencia IS NOT NULL AND estado <> 'RECHAZADO';

CREATE INDEX IX_Pago_Cita   ON cobro.Pago (id_cita);
CREATE INDEX IX_Pago_Estado ON cobro.Pago (estado, registrado_en);

CREATE TABLE cobro.Recibo (
    id_recibo  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Recibo PRIMARY KEY,
    numero     BIGINT       NOT NULL CONSTRAINT DF_Recibo_numero DEFAULT (NEXT VALUE FOR cobro.SeqRecibo)
                            CONSTRAINT UQ_Recibo_numero UNIQUE,
    id_pago    INT          NOT NULL CONSTRAINT UQ_Recibo_pago UNIQUE
                            CONSTRAINT FK_Recibo_Pago REFERENCES cobro.Pago (id_pago),
    emitido_en DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    emitido_por INT         NOT NULL CONSTRAINT FK_Recibo_Usuario REFERENCES seg.Usuario (id_usuario)
);
GO

/* ---------------------------------------------------------------------------
   HC - Historia clínica (formulario 008 + hoja de evolución y prescripciones)
   --------------------------------------------------------------------------- */
CREATE SEQUENCE hc.SeqHistoria AS INT START WITH 1 INCREMENT BY 1;
GO

CREATE TABLE hc.HistoriaClinica (
    id_historia     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Historia PRIMARY KEY,
    id_paciente     INT  NOT NULL CONSTRAINT UQ_Historia_paciente UNIQUE
                         CONSTRAINT FK_Historia_Paciente REFERENCES pac.Paciente (id_paciente),
    -- Número de historia. Al migrar historias en papel se puede insertar el número existente.
    numero_historia INT  NOT NULL CONSTRAINT DF_Historia_numero DEFAULT (NEXT VALUE FOR hc.SeqHistoria)
                         CONSTRAINT UQ_Historia_numero UNIQUE,
    fecha_apertura  DATE NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    ultima_atencion DATE NULL
);

-- Admisión y atención (secciones del formulario 008)
CREATE TABLE hc.Atencion (
    id_atencion        BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Atencion PRIMARY KEY,
    id_historia        INT          NOT NULL CONSTRAINT FK_Atencion_Historia REFERENCES hc.HistoriaClinica (id_historia),
    id_cita            BIGINT       NULL     CONSTRAINT FK_Atencion_Cita REFERENCES agenda.Cita (id_cita),
    id_doctor          INT          NULL     CONSTRAINT FK_Atencion_Doctor REFERENCES agenda.Doctor (id_doctor),
    origen             VARCHAR(10)  NOT NULL
        CONSTRAINT CK_Atencion_origen CHECK (origen IN ('CITA', 'EMERGENCIA', 'SIN_CITA')),
    ingreso_en         DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    -- 1. Admisión
    forma_llegada      VARCHAR(11)  NULL
        CONSTRAINT CK_Atencion_llegada CHECK (forma_llegada IN ('AMBULATORIO', 'AMBULANCIA', 'OTRO')),
    fuente_informacion NVARCHAR(60)  NULL,
    entrega_paciente   NVARCHAR(100) NULL,                    -- institución o persona que entrega al paciente
    telefono_entrega   VARCHAR(20)   NULL,
    -- 2 a 5. Motivo, evento externo, antecedentes y enfermedad actual
    motivo_consulta    NVARCHAR(500) NOT NULL,
    evento_externo     NVARCHAR(500) NULL,                    -- accidente, violencia o intoxicación
    antecedentes       NVARCHAR(MAX) NULL,
    enfermedad_actual  NVARCHAR(MAX) NULL,
    -- 7 a 12. Examen físico, exámenes y plan de tratamiento
    examen_fisico      NVARCHAR(MAX) NULL,
    examenes_solicitados NVARCHAR(MAX) NULL,
    plan_tratamiento   NVARCHAR(MAX) NULL,
    -- 13. Condición al egreso
    condicion_egreso   VARCHAR(15)  NULL
        CONSTRAINT CK_Atencion_egreso CHECK (condicion_egreso IN
            ('ALTA', 'OBSERVACION', 'HOSPITALIZACION', 'REFERENCIA', 'ALTA_VOLUNTARIA')),
    egreso_en          DATETIME2(0) NULL,
    registrado_por     INT          NOT NULL CONSTRAINT FK_Atencion_Usuario REFERENCES seg.Usuario (id_usuario),
    CONSTRAINT CK_Atencion_fechas CHECK (egreso_en IS NULL OR egreso_en >= ingreso_en)
);

-- Una cita genera como máximo una atención
CREATE UNIQUE INDEX UX_Atencion_Cita ON hc.Atencion (id_cita) WHERE id_cita IS NOT NULL;
CREATE INDEX IX_Atencion_Historia ON hc.Atencion (id_historia, ingreso_en DESC);
GO

-- Mantiene la fecha de última atención (insumo del archivo activo/pasivo)
CREATE TRIGGER hc.TR_Atencion_UltimaAtencion
ON hc.Atencion
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE h
       SET ultima_atencion = x.ultima
      FROM hc.HistoriaClinica AS h
      JOIN (SELECT id_historia, MAX(CAST(ingreso_en AS DATE)) AS ultima
              FROM inserted GROUP BY id_historia) AS x
        ON x.id_historia = h.id_historia
     WHERE h.ultima_atencion IS NULL OR h.ultima_atencion < x.ultima;
END;
GO

-- Constantes vitales (varias por atención: cambian en cada toma)
CREATE TABLE hc.ConstantesVitales (
    id_constantes           BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Constantes PRIMARY KEY,
    id_atencion             BIGINT       NOT NULL CONSTRAINT FK_Constantes_Atencion REFERENCES hc.Atencion (id_atencion),
    tomado_por              INT          NOT NULL CONSTRAINT FK_Constantes_Usuario REFERENCES seg.Usuario (id_usuario),
    tomado_en               DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    presion_sistolica       SMALLINT     NULL,
    presion_diastolica      SMALLINT     NULL,
    frecuencia_cardiaca     SMALLINT     NULL,
    frecuencia_respiratoria SMALLINT     NULL,
    temperatura_c           DECIMAL(4,1) NULL,
    saturacion_o2           TINYINT      NULL CONSTRAINT CK_Constantes_sato2 CHECK (saturacion_o2 BETWEEN 0 AND 100),
    peso_kg                 DECIMAL(5,2) NULL,
    talla_cm                DECIMAL(5,1) NULL,
    glucosa_mgdl            SMALLINT     NULL,
    escala_glasgow          TINYINT      NULL CONSTRAINT CK_Constantes_glasgow CHECK (escala_glasgow BETWEEN 3 AND 15)
);
CREATE INDEX IX_Constantes_Atencion ON hc.ConstantesVitales (id_atencion, tomado_en);

CREATE TABLE hc.Diagnostico (
    id_diagnostico BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Diagnostico PRIMARY KEY,
    id_atencion    BIGINT        NOT NULL CONSTRAINT FK_Diagnostico_Atencion REFERENCES hc.Atencion (id_atencion),
    codigo_cie10   VARCHAR(8)    NULL,
    descripcion    NVARCHAR(250) NOT NULL,
    tipo           VARCHAR(10)   NOT NULL
        CONSTRAINT CK_Diagnostico_tipo CHECK (tipo IN ('PRESUNTIVO', 'DEFINITIVO'))
);
CREATE INDEX IX_Diagnostico_Atencion ON hc.Diagnostico (id_atencion);

-- Hoja de evolución y prescripciones
CREATE TABLE hc.Evolucion (
    id_evolucion BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Evolucion PRIMARY KEY,
    id_atencion  BIGINT        NOT NULL CONSTRAINT FK_Evolucion_Atencion REFERENCES hc.Atencion (id_atencion),
    id_doctor    INT           NOT NULL CONSTRAINT FK_Evolucion_Doctor REFERENCES agenda.Doctor (id_doctor),
    registrado_en DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    nota         NVARCHAR(MAX) NOT NULL
);
CREATE INDEX IX_Evolucion_Atencion ON hc.Evolucion (id_atencion, registrado_en);

CREATE TABLE hc.Prescripcion (
    id_prescripcion BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Prescripcion PRIMARY KEY,
    id_evolucion    BIGINT        NOT NULL CONSTRAINT FK_Prescripcion_Evolucion REFERENCES hc.Evolucion (id_evolucion),
    medicamento     NVARCHAR(150) NOT NULL,
    dosis           NVARCHAR(60)  NOT NULL,
    via             NVARCHAR(30)  NULL,
    frecuencia      NVARCHAR(60)  NULL,
    duracion        NVARCHAR(60)  NULL,
    indicaciones    NVARCHAR(300) NULL
);
CREATE INDEX IX_Prescripcion_Evolucion ON hc.Prescripcion (id_evolucion);
GO

-- Archivo activo / pasivo según años sin atención (parámetro ARCHIVO_PASIVO_ANIOS)
CREATE VIEW hc.vw_HistoriaArchivo
AS
SELECT h.id_historia,
       h.numero_historia,
       h.id_paciente,
       h.ultima_atencion,
       CASE WHEN COALESCE(h.ultima_atencion, h.fecha_apertura)
                 < DATEADD(YEAR, -CAST(p.valor AS INT), CAST(SYSDATETIME() AS DATE))
            THEN 'PASIVO' ELSE 'ACTIVO' END AS archivo
  FROM hc.HistoriaClinica AS h
 CROSS JOIN cfg.Parametro AS p
 WHERE p.clave = 'ARCHIVO_PASIVO_ANIOS';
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
                             JOIN agenda.DoctorEspecialidad AS de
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
    IF NOT EXISTS (SELECT 1 FROM agenda.Doctor WHERE id_doctor = @id_doctor AND activo = 1)
        THROW 50002, N'Doctor inexistente o inactivo.', 1;
    IF NOT EXISTS (SELECT 1 FROM agenda.DoctorEspecialidad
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
   PROCEDIMIENTOS - Cobros
   --------------------------------------------------------------------------- */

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
GO

-- CU-07: valida o rechaza un pago. Si se aprueba, confirma la cita y emite el recibo.
CREATE PROCEDURE cobro.sp_ValidarPago
    @id_pago       INT,
    @id_validador  INT,
    @aprobar       BIT,
    @motivo_rechazo NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @aprobar = 0 AND (@motivo_rechazo IS NULL OR LTRIM(RTRIM(@motivo_rechazo)) = N'')
        THROW 50040, N'Debe indicar el motivo del rechazo.', 1;

    BEGIN TRANSACTION;

    DECLARE @id_cita BIGINT;

    UPDATE cobro.Pago
       SET estado = CASE WHEN @aprobar = 1 THEN 'VALIDADO' ELSE 'RECHAZADO' END,
           validado_por = @id_validador, validado_en = SYSDATETIME(),
           motivo_rechazo = CASE WHEN @aprobar = 1 THEN NULL ELSE @motivo_rechazo END,
           @id_cita = id_cita
     WHERE id_pago = @id_pago AND estado = 'POR_VALIDAR';

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50041, N'El pago no existe o ya fue procesado.', 1;
    END

    IF @aprobar = 1
    BEGIN
        IF @id_cita IS NOT NULL
            UPDATE agenda.Cita SET estado = 'CONFIRMADA'
             WHERE id_cita = @id_cita AND estado = 'PENDIENTE_PAGO';

        INSERT cobro.Recibo (id_pago, emitido_por) VALUES (@id_pago, @id_validador);
    END

    COMMIT TRANSACTION;
END;
GO

/* ---------------------------------------------------------------------------
   SEGURIDAD A NIVEL DE BASE DE DATOS (recomendado)
   La aplicación no borra datos directamente: lo hace solo mediante procedimientos
   (el encadenamiento de propiedad permite el DELETE interno de los procedimientos).
   --------------------------------------------------------------------------- */
CREATE ROLE rol_aplicacion;

GRANT SELECT, INSERT, UPDATE ON SCHEMA::cfg    TO rol_aplicacion;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::seg    TO rol_aplicacion;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::pac    TO rol_aplicacion;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::agenda TO rol_aplicacion;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::cobro  TO rol_aplicacion;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::hc     TO rol_aplicacion;
GRANT EXECUTE ON SCHEMA::agenda TO rol_aplicacion;
GRANT EXECUTE ON SCHEMA::cobro  TO rol_aplicacion;

DENY DELETE ON SCHEMA::seg    TO rol_aplicacion;
DENY DELETE ON SCHEMA::pac    TO rol_aplicacion;
DENY DELETE ON SCHEMA::agenda TO rol_aplicacion;
DENY DELETE ON SCHEMA::cobro  TO rol_aplicacion;
DENY DELETE ON SCHEMA::hc     TO rol_aplicacion;
GO

/* ---------------------------------------------------------------------------
   DATOS SEMILLA POR COMPLETAR (catálogo real de la clínica)
   --------------------------------------------------------------------------- */
-- INSERT agenda.Especialidad (nombre) VALUES (N'Medicina general'), (N'Odontología'), ... ;  -- las 17 especialidades
-- INSERT agenda.Servicio (id_especialidad, nombre, duracion_min, tarifa)
-- VALUES (1, N'Consulta de medicina general', 30, 25.00), (2, N'Limpieza dental', 45, 30.00);
