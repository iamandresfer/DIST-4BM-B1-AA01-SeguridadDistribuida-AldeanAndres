/* AA01 - NotificacionesDB: registro de envíos. Nunca guardar tokens ni contraseñas */
IF DB_ID('AA01NotificacionesDB') IS NULL
BEGIN
    CREATE DATABASE AA01NotificacionesDB;
END;
GO

USE AA01NotificacionesDB;
GO

IF OBJECT_ID('dbo.EnviosCorreo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EnviosCorreo
    (
        Id            uniqueidentifier NOT NULL,
        Para          nvarchar(256) NOT NULL,
        Asunto        nvarchar(200) NOT NULL,
        Plantilla     nvarchar(100) NULL,
        Estado        nvarchar(50) NOT NULL CONSTRAINT DF_EnviosCorreo_Estado DEFAULT ('Pendiente'),
        FechaCreacion datetime2 NOT NULL CONSTRAINT DF_EnviosCorreo_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        FechaEnvio    datetime2 NULL,
        Error         nvarchar(200) NULL,
        CONSTRAINT PK_EnviosCorreo PRIMARY KEY CLUSTERED (Id ASC)
    );
    CREATE INDEX IX_EnviosCorreo_FechaCreacion ON dbo.EnviosCorreo (FechaCreacion DESC);
END;
GO
