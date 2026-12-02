# AA01 - Autenticación y seguridad distribuida

Tres APIs independientes con **ASP.NET Core Web API** (`net10.0`), **SQL Server**, **Entity Framework Core**, **ASP.NET Core Identity**, **JWT**, **Google/OpenID Connect** e **IHttpClientFactory**. Cada servicio tiene su propio controlador, su propio `DbContext` y su propia base de datos. No se comparte `DbContext` ni se consultan tablas de otra API.

> Solución nueva y exclusiva de AA01. No depende de AD01: los microservicios `Catalogo.Api`, `Inventario.Api` y `Pedidos.Api` de la actividad anterior solo son **contexto funcional** de la comercializadora, no se modifican ni se referencian.

---

## 1. Arquitectura

| Microservicio | Responsabilidad | Base de datos | HTTP | HTTPS | Swagger |
|---------------|-----------------|---------------|------|-------|---------|
| `Auth.Api` | Identidad, roles, login local, Google OIDC, JWT, tokens de recuperación, administración | `AA01AuthDB` | `http://localhost:5151` | `https://localhost:7151` | `/swagger/index.html` |
| `Usuarios.Api` | Perfiles, acceso solo al propio, aviso de modificación | `AA01UsuariosDB` | `http://localhost:5152` | `https://localhost:7152` | `/swagger/index.html` |
| `Notificaciones.Api` | Envío real por SMTP y registro de envíos | `AA01NotificacionesDB` | `http://localhost:5153` | `https://localhost:7153` | `/swagger/index.html` |

Diagrama: [`docs/arquitectura.md`](docs/arquitectura.md).

La correlación entre bases es únicamente `UsuarioId` (`Guid`). No existen foreign keys entre bases de datos.

---

## 2. Requisitos

- .NET SDK 10 (targeting pack `10.0.x`; probado con SDK 11.0.100)
- SQL Server local en `localhost` con autenticación de Windows
- Postman
- Cuenta Gmail con **verificación en 2 pasos** y **contraseña de aplicación**
- Proyecto de Google Cloud con credenciales OAuth de prueba

---

## 3. Base de datos (primero)

Los scripts son idempotentes y se ejecutan **antes** de arrancar el código:

```powershell
sqlcmd -S localhost -E -i Database\Scripts\01_CreateAuthDB.sql
sqlcmd -S localhost -E -i Database\Scripts\02_CreateUsuariosDB.sql
sqlcmd -S localhost -E -i Database\Scripts\03_CreateNotificacionesDB.sql
```

Detalle en [`Database/README.md`](Database/README.md). No se usan migraciones en runtime.

---

## 4. Secretos (User Secrets)

Ningún secreto va en `appsettings.json` ni en GitHub. La clave JWT y la clave interna deben ser **idénticas** en los proyectos que las comparten.

```powershell
# Auth.Api
dotnet user-secrets init --project Auth.Api
dotnet user-secrets set "Jwt:Key" "CLAVE_LARGA_ALEATORIA_32_CARACTERES_O_MAS" --project Auth.Api
dotnet user-secrets set "InternalApi:ApiKey" "CLAVE_INTERNA_LARGA_ALEATORIA" --project Auth.Api
dotnet user-secrets set "SeedAdmin:Password" "ClaveAdmin123*" --project Auth.Api
dotnet user-secrets set "Authentication:Google:ClientId" "TU_CLIENT_ID" --project Auth.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "TU_CLIENT_SECRET" --project Auth.Api

# Usuarios.Api (la misma Jwt:Key y la misma InternalApi:ApiKey)
dotnet user-secrets init --project Usuarios.Api
dotnet user-secrets set "Jwt:Key" "CLAVE_LARGA_ALEATORIA_32_CARACTERES_O_MAS" --project Usuarios.Api
dotnet user-secrets set "InternalApi:ApiKey" "CLAVE_INTERNA_LARGA_ALEATORIA" --project Usuarios.Api

# Notificaciones.Api (la misma InternalApi:ApiKey + contraseña de aplicación de Gmail)
dotnet user-secrets init --project Notificaciones.Api
dotnet user-secrets set "InternalApi:ApiKey" "CLAVE_INTERNA_LARGA_ALEATORIA" --project Notificaciones.Api
dotnet user-secrets set "Smtp:Password" "CONTRASENA_DE_APLICACION_GMAIL_16_CARACTERES" --project Notificaciones.Api
```

La configuración de Google (proyecto, consent screen, URI de redirección) está en [`docs/GOOGLE_OIDC_SETUP.md`](docs/GOOGLE_OIDC_SETUP.md).

---

## 5. Cómo ejecutar

Certificado HTTPS local (necesario para Google y para los enlaces del correo):

```powershell
dotnet dev-certs https --trust
```

Tres terminales (o el perfil `Simultaneo` del `.slnLaunch.user` en Visual Studio):

```powershell
dotnet run --project Auth.Api           --launch-profile https
dotnet run --project Usuarios.Api       --launch-profile https
dotnet run --project Notificaciones.Api --launch-profile https
```

Compilar toda la solución:

```powershell
dotnet build AA01-Distribuidas.slnx
```

Páginas HTML mínimas servidas por `Auth.Api`:

- `https://localhost:7151/` → botón "Ingresar con Google"
- `https://localhost:7151/reset-password.html` → destino del enlace recibido por correo

---

## 6. Flujos distribuidos

| # | Flujo | Inicia → Recibe | Endpoint | Éxito | Fallo |
|---|-------|-----------------|----------|-------|-------|
| 1 | Registro | Auth → Usuarios | `POST /api/perfiles/interno` | Perfil creado | Se elimina la identidad; `502` genérico, cuenta no activa |
| 1b | Registro | Auth → Notificaciones | `POST /api/notificaciones/envios` | Correo de bienvenida | Se registra el fallo; no se divulga |
| 2 | Login local | Cliente → Auth | `POST /api/auth/login` | JWT firmado | `401` genérico; bloqueo tras 5 fallos |
| 3 | Google | Navegador → Auth | `GET /api/auth/google-login` → callback | JWT propio con rol `Cliente` | Sin JWT si el `id_token` es inválido |
| 4 | Recuperación | Auth → Notificaciones | `POST /api/notificaciones/envios` | `202` genérico + correo real | `202` genérico; token nunca en logs |
| 5 | Perfil | Cliente → Usuarios | `GET/PUT /api/perfiles/me` | Datos propios | `401` sin token, `403` si es ajeno |
| 6 | Administración | Admin → Auth | `PATCH /api/auth/usuarios/{id}/roles` y `/estado` | Cambio persistido | `403` para Cliente; último admin protegido |

---

## 7. Endpoints

### Auth.Api

| Método | Ruta | Acceso | Descripción |
|--------|------|--------|-------------|
| `POST` | `/api/auth/register` | Público | Registro de Cliente + perfil + correo |
| `POST` | `/api/auth/login` | Público | Login local, emite JWT |
| `POST` | `/api/auth/forgot-password` | Público | Recuperación con respuesta genérica |
| `POST` | `/api/auth/reset-password` | Público | Cambio con token de un solo uso |
| `POST` | `/api/auth/change-password` | JWT | Cambio con contraseña actual |
| `GET` | `/api/auth/google-login` | Público | Inicia OIDC con Google |
| `GET` | `/api/auth/google-callback` | Público | Valida identidad externa y emite JWT |
| `GET` | `/api/auth/usuarios` | Admin | Lista usuarios con roles |
| `PATCH` | `/api/auth/usuarios/{id}/roles` | Admin | Cambia rol (`Cliente`/`Administrador`) |
| `PATCH` | `/api/auth/usuarios/{id}/estado` | Admin | Habilita/deshabilita cuenta |

### Usuarios.Api

| Método | Ruta | Acceso | Descripción |
|--------|------|--------|-------------|
| `POST` | `/api/perfiles/interno` | API Key | Creación de perfil desde Auth.Api |
| `GET` | `/api/perfiles/me` | JWT | Perfil propio |
| `PUT` | `/api/perfiles/me` | JWT | Modificación de datos propios |
| `GET` | `/api/perfiles/{id}` | JWT (propietario o Admin) | Perfil por `UsuarioId` |
| `GET` | `/api/perfiles` | Admin | Listado de perfiles |

### Notificaciones.Api

| Método | Ruta | Acceso | Descripción |
|--------|------|--------|-------------|
| `POST` | `/api/notificaciones/envios` | API Key | Envío real por SMTP; `?delay=10000` solo en Development |
| `GET` | `/api/notificaciones/envios` | API Key | Historial de envíos (sin tokens) |

---

## 8. Seguridad

- Contraseñas hasheadas con `PasswordHasher` de Identity (PBKDF2); nunca texto plano ni SHA-256 directo.
- JWT HMAC-SHA256 con `iss`, `aud`, `exp` (15 min) y validación de firma en `Auth.Api` y `Usuarios.Api`.
- Claim `stamp`: `Auth.Api` compara el hash del `securityStamp` en cada petición y refresca los roles desde `AuthDB`, por lo que desactivar una cuenta o cambiar roles tiene efecto inmediato. En `Usuarios.Api` el cambio se aplica en el próximo token (≤15 min).
- Google: el handler valida firma, issuer, audience y expiración; se comprueba `email_verified`; vinculación por `sub`; si el correo ya existe localmente pero el `sub` es nuevo, **no se vincula automáticamente**: se crea una cuenta `Cliente` con alias (`usuario+googleXXXXXXXXXX@dominio`) y su perfil en `Usuarios.Api`; rol `Cliente` por defecto.
- Bloqueo por 5 intentos fallidos durante 5 minutos; respuestas `401` genéricas.
- API Key de servicio (`X-Service-Key`) en las llamadas internas a Notificaciones.Api y a la creación de perfiles.
- Protección del último administrador activo.
- HTTPS, secretos en User Secrets, validaciones en servidor y códigos `401`/`403`/`400` coherentes.
- Timeout explícito de 5 s en los `HttpClient`; `TaskCanceledException` se distingue de un 504 de gateway (no se genera 504 artificialmente).

---

## 9. Postman

Archivos en [`Postman/`](Postman):

- `AA01-SeguridadDistribuida.postman_collection.json`
- `AA01-SeguridadDistribuida.postman_environment.json`
- `Postman-Pruebas.md` — bodies y scripts en el mismo formato que `Swagger-Pruebas.md` de AD01

Importar la colección y el environment, seleccionar **AA01 - Local** y completar solo en la copia local `adminPassword`, `serviceKey` y `resetToken`. La colección guarda automáticamente `usuarioId`, `jwtCliente` y `jwtAdmin` mediante scripts `Tests`.

| Caso | Resultado esperado |
|------|--------------------|
| 1-2 | Registro correcto / rechazo por duplicado |
| 3 | JWT válido / `401` y bloqueo por fallos |
| 4-5 | `401` sin token, `403` para perfil ajeno o ruta admin |
| 6 | Cambio de rol/estado persistido |
| 7-8 | Google real desde navegador / token inválido sin JWT |
| 9-11 | Correo real, reset válido, token vencido/reutilizado rechazado |
| 12-15 | Caída de Usuarios/Notificaciones, timeout, endpoint sin API key |
| 16 | Cambio de contraseña con contraseña actual incorrecta → `400` |

---

## 10. Estructura del repositorio

```
AA01-Distribuidas/
|-- AA01-Distribuidas.slnx
|-- Auth.Api/
|   |-- Controllers/   (Auth, Admin, Google)
|   |-- Data/          (AuthDbContext)
|   |-- DTOs/
|   |-- Models/        (AppUser, AppRole)
|   |-- Services/      (JwtTokenService, UsuariosClient, NotificacionesClient)
|   |-- wwwroot/       (index.html, reset-password.html)
|   |-- Program.cs
|   `-- appsettings.json
|-- Usuarios.Api/
|   |-- Controllers/   (Perfiles)
|   |-- Data/          (UsuariosDBContext)
|   |-- Middleware/    (ApiKeyMiddleware)
|   |-- Models/        (Perfil)
|   |-- Services/      (NotificacionesClient)
|   `-- Program.cs
|-- Notificaciones.Api/
|   |-- Controllers/   (Notificaciones)
|   |-- Data/          (NotificacionesDBContext)
|   |-- Middleware/    (ApiKeyMiddleware)
|   |-- Models/        (EnvioCorreo)
|   |-- Services/      (EmailSender)
|   `-- Program.cs
|-- Database/Scripts/  (01, 02, 03)
|-- Postman/           (colección, environment, Postman-Pruebas.md)
|-- docs/              (arquitectura, GOOGLE_OIDC_SETUP)
`-- README.md
```

---

## 11. Criterios de éxito

Los tres servicios arrancan por separado, las tres BDs existen, el registro crea identidad y perfil, el JWT protege `Usuarios.Api`, Google emite un JWT local, la recuperación llega a `andresaldean11@gmail.com` con un enlace funcional, y las 16 pruebas de Postman pasan. Ningún secreto, token activo ni contraseña aparece en el repositorio.
