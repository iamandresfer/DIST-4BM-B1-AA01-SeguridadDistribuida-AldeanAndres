# Google OpenID Connect — pasos mínimos (AA01)

Cuenta de prueba: `andresaldean11@gmail.com`.
URI de redirección: `https://localhost:7151/signin-google` (puerto HTTPS fijo de `Auth.Api`).

## 1. Proyecto en Google Cloud

1. Entra a https://console.cloud.google.com/ y crea un proyecto, por ejemplo `AA01-SeguridadDistribuida`.
2. (Opcional) En "APIs y servicios" no hace falta habilitar Gmail API ni People API para el login OIDC; el cliente OAuth basta.

## 2. Pantalla de consentimiento

1. "APIs y servicios" → "Pantalla de consentimiento de OAuth".
2. Tipo de usuario: **Externo**.
3. Estado de publicación: **Prueba** (no publicar).
4. Datos: nombre de la app, correo de soporte `andresaldean11@gmail.com`, dominio autorizado = dejar vacío o `localhost`.
5. En "Usuarios de prueba" añade **`andresaldean11@gmail.com`**. Sin esto el login dará error `403 access_denied`.
6. Guárdalo. No hace falta verificación de Google.

## 3. Credenciales OAuth

1. "APIs y servicios" → "Credenciales" → "Crear credenciales" → **ID de cliente OAuth**.
2. Tipo de aplicación: **Aplicación web**.
3. Nombre: `AA01-Auth-Api`.
4. En "URI de redireccionamiento autorizadas" añade exactamente:
   `https://localhost:7151/signin-google`
5. Crear. Copia el **Client ID** y el **Client secret** (solo los usarás localmente).

## 4. Secretos en la máquina (nunca en el repo)

Desde la carpeta de la solución, ejecuta en PowerShell:

```powershell
dotnet user-secrets init --project Auth.Api
dotnet user-secrets set "Authentication:Google:ClientId" "TU_CLIENT_ID" --project Auth.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "TU_CLIENT_SECRET" --project Auth.Api
```

`appsettings.json` solo debe contener valores vacíos o de ejemplo. Verifica con `dotnet user-secrets list --project Auth.Api`.

## 5. Certificado HTTPS local

```powershell
dotnet dev-certs https --clean
dotnet dev-certs https --trust
```

Si el puerto Cambia, actualiza la URI autorizada en Google Cloud.

## 6. Comprobación

1. Arranca `Auth.Api` con el perfil HTTPS y abre `https://localhost:7151/` (página HTML mínima con el botón "Ingresar con Google", que apunta a `GET /api/auth/google-login`).
2. El botón lanza el challenge OIDC; tras el consentimiento, Google redirige a `https://localhost:7151/signin-google` (callback del handler) y este redirige internamente a `GET /api/auth/google-callback`, donde se emite el JWT propio.
3. En el callback: el handler ya validó firma, `iss`, `aud` y `exp`; el código debe comprobar `email_verified`, buscar/vincular por **`sub`** y emitir el **JWT propio** de la aplicación con rol `Cliente`.
4. Si el correo coincide con una cuenta local pero el `sub` es nuevo: **no vincular automáticamente**. Se crea una cuenta `Cliente` distinta con un alias del correo (`usuario+googleXXXXXXXXXX@dominio`) para respetar `RequireUniqueEmail`, se registra el login por `sub` y se crea su perfil en `Usuarios.Api`. Documentar este comportamiento en la defensa.

## 7. Recordatorios

- El `id_token` de Google no se usa para autorizar las APIs internas; solo `Auth.Api` lo intercambia por su JWT.
- Nunca subir Client ID/secret reales, tokens ni correos de prueba al repositorio.
- Para regenerar: Credenciales → editar el cliente OAuth → "Restablecer secreto".
