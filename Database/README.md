# Bases de datos

Las tres bases se crean con scripts SQL antes de ejecutar el código (no se usan migraciones en runtime, igual que en AD01).

## Orden de ejecución

Ejecutar en SQL Server Management Studio o con `sqlcmd`:

```powershell
sqlcmd -S localhost -E -i Database\Scripts\01_CreateAuthDB.sql
sqlcmd -S localhost -E -i Database\Scripts\02_CreateUsuariosDB.sql
sqlcmd -S localhost -E -i Database\Scripts\03_CreateNotificacionesDB.sql
```

| Script | Base | Contenido |
|--------|------|-----------|
| `01_CreateAuthDB.sql` | `AA01AuthDB` | Tablas de ASP.NET Core Identity + columnas `Nombre`, `Activo`, `FechaCreacion` |
| `02_CreateUsuariosDB.sql` | `AA01UsuariosDB` | `Perfiles` (clave `UsuarioId` compartido, sin FK cruzada) |
| `03_CreateNotificacionesDB.sql` | `AA01NotificacionesDB` | `EnviosCorreo` (sin tokens ni contraseñas) |

Los scripts son idempotentes: se pueden volver a ejecutar sin borrar datos.

## Seeding

`Auth.Api` crea al arrancar los roles `Cliente` y `Administrador`, y el usuario administrador inicial indicado en `SeedAdmin:Email` con la contraseña de `SeedAdmin:Password` (configurada con User Secrets). No hay endpoint público para crear administradores.

## Limpieza

Para repetir las pruebas desde cero:

```sql
SET QUOTED_IDENTIFIER ON; -- requerido por los índices filtrados de Identity
GO
USE AA01AuthDB;      DELETE FROM AspNetUserRoles; DELETE FROM AspNetUserLogins; DELETE FROM AspNetUserClaims; DELETE FROM AspNetUserTokens; DELETE FROM AspNetUsers; DELETE FROM AspNetRoleClaims; DELETE FROM AspNetRoles;
USE AA01UsuariosDB;  DELETE FROM Perfiles;
USE AA01NotificacionesDB; DELETE FROM EnviosCorreo;
```

Tras borrar, reinicia `Auth.Api` para que vuelva a crear los roles y el administrador inicial.
