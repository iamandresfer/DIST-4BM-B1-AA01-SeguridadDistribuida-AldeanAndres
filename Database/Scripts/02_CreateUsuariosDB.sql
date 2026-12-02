/* AA01 - UsuariosDB: perfiles. UsuarioId es un identificador compartido, NO una FK a AuthDB */
IF DB_ID('AA01UsuariosDB') IS NULL
BEGIN
    CREATE DATABASE AA01UsuariosDB;
END;
GO

USE AA01UsuariosDB;
GO

IF OBJECT_ID('dbo.Perfiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Perfiles
    (
        UsuarioId        uniqueidentifier NOT NULL,
        Nombre           nvarchar(150) NOT NULL,
        Correo           nvarchar(256) NOT NULL,
        Telefono         nvarchar(50) NULL,
        Ciudad           nvarchar(100) NULL,
        FechaCreacion    datetime2 NOT NULL CONSTRAINT DF_Perfiles_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        FechaModificacion datetime2 NULL,
        CONSTRAINT PK_Perfiles PRIMARY KEY CLUSTERED (UsuarioId ASC)
    );
    CREATE UNIQUE INDEX IX_Perfiles_Correo ON dbo.Perfiles (Correo ASC);
END;
GO
