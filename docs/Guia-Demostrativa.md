
---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

# Guía demostrativa — AA01 Autenticación y Seguridad Distribuida

Esta guía complementa `Postman/Postman-Pruebas.md` y el `README.md`. Cada caso indica **dónde** se ejecuta, **qué enlace o ruta** se usa, **qué se valida** y **qué evidencia** conviene guardar.

> Resultado real ya obtenido: el ingreso con Google funcionó con la cuenta `andresaldean.info@gmail.com`, rol local `Cliente` y JWT emitido por `Auth.Api`. La cuenta SMTP para la recuperación es `andresaldean11@gmail.com`; son cuentas distintas y eso es correcto.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 1. Enlaces y archivos de la demostración

| Recurso                           | Enlace o ruta                                                 | Dónde se usa                                    |
|-----------------------------------|---------------------------------------------------------------|-------------------------------------------------|
| Página mínima de Auth             | `https://localhost:7151/`                                     | Botón “Ingresar con Google”                     |
| Login con Google                  | `https://localhost:7151/api/auth/google-login`                | Inicia el flujo OIDC                            |
| Callback manual sin sesión        | `https://localhost:7151/api/auth/google-callback`             | Caso 8: demuestra que sin id_token no hay JWT   |
| Página de restablecimiento        | `https://localhost:7151/reset-password.html`                  | Se abre desde el correo recibido                |
| Swagger Auth                      | `https://localhost:7151/swagger/index.html`                   | Registro, login, recuperación, administración   |
| Swagger Usuarios                  | `https://localhost:7152/swagger/index.html`                   | Perfiles propios y listado                      |
| Swagger Notificaciones            | `https://localhost:7153/swagger/index.html`                   | Envíos e historial                              |
| Gmail                             | `https://mail.google.com`                                     | Recepción de enlaces y correos de aviso         |
| Colección Postman                 | `Postman/AA01-SeguridadDistribuida.postman_collection.json`   | Evidencia oficial de los 16 casos               |
| Environment Postman               | `Postman/AA01-SeguridadDistribuida.postman_environment.json`  | Variables sin secretos                          |
| Guía Postman detallada            | `Postman/Postman-Pruebas.md`                                  | Bodies y scripts `Tests`                        |
| Scripts SQL                       | `Database/Scripts/01_...sql`, `02_...sql`, `03_...sql`        | Creación y limpieza de BDs                      |

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 2. Condiciones previas

Antes de empezar, verifica esto:

1. Las tres APIs están ejecutándose con perfil HTTPS.
2. Las tres BDs existen: `AA01AuthDB`, `AA01UsuariosDB`, `AA01NotificacionesDB`.
3. `Auth.Api` creó los roles `Cliente` y `Administrador` y el usuario `admin@aa01.local`.
4. Google Cloud tiene:
   - URI autorizada: `https://localhost:7151/signin-google`.
   - Usuario de prueba: la cuenta Google que vayas a usar.
5. Los secretos ya están en User Secrets, no en `appsettings.json`.

Leyenda de “dónde”:

| Lugar            | Para qué sirve                                             |
|------------------|------------------------------------------------------------|
| **Navegador**    | Flujo real de Google y apertura del enlace del correo      |
| **Swagger UI**   | Llamadas manuales rápidas; usa el botón `Authorize`        |
| **Postman**      | Colección oficial, scripts automáticos y evidencia         |
| **Gmail**        | Recepción de bienvenida, recuperación y aviso de perfil    |
| **SQL Server**   | Comprobar tablas y limpiar datos entre pruebas             |

Para autorizar en Swagger, pulsa `Authorize`, pega el JWT y acepta. Si el cuadro pide el valor completo, escribe `Bearer <token>`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 3. Estado actual de los datos

En este momento ya existen:

| Registro          | Valor                         | Contraseña                                    |
|-------------------|-------------------------------|-----------------------------------------------|
| Administrador     | `admin@aa01.local`            | La configurada en `SeedAdmin:Password`        |
| Cliente local     | `cliente1@ejemplo.com`        | `Clave123*`                                   |
| Cliente Google    | `andresaldean.info@gmail.com` | No tiene contraseña local; entra por Google   |

Si quieres repetir el caso 1 desde cero, usa otro correo o limpia las BDs con `Database/README.md` y reinicia `Auth.Api`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

# 4. Casos de prueba

## Caso 1 — Registro de Cliente

| Campo           | Detalle                                                                   |
|-----------------|---------------------------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                                                    |
| **Enlace**      | `POST https://localhost:7151/api/auth/register`                           |
| **Qué valida**  | Creación de identidad en `AuthDB`, perfil en `UsuariosDB` y rol `Cliente` |

```json
{
  "nombre": "Andres Aldean",
  "correo": "cliente1@ejemplo.com",
  "password": "Clave123*",
  "confirmarPassword": "Clave123*"
}
```

**Esperado:** `201 Created` con `usuarioId`, `correo`, `rol: "Cliente"` y mensaje de bienvenida.

**Evidencia:** captura del `201`, fila en `AA01UsuariosDB.dbo.Perfiles` y correo de bienvenida en Gmail.

------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 2 — Registro duplicado

| Campo           | Detalle                                         |
|-----------------|-------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                          |
| **Enlace**      | `POST https://localhost:7151/api/auth/register` |
| **Qué valida**  | No se crean cuentas repetidas por correo        |

Usa el mismo body del caso 1:

```json
{
  "nombre": "Andres Aldean",
  "correo": "cliente1@ejemplo.com",
  "password": "Clave123*",
  "confirmarPassword": "Clave123*"
}
```

**Esperado:** `400 Bad Request` con `"El correo ya está registrado."`.

------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 3 — Login local y bloqueo

| Campo           | Detalle                                                        |
|-----------------|----------------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                                         |
| **Enlace**      | `POST https://localhost:7151/api/auth/login`                   |
| **Qué valida**  | Emisión de JWT, contraseña hasheada y bloqueo tras 5 fallos    |

```json
{
  "correo": "cliente1@ejemplo.com",
  "password": "Clave123*"
}
```

**Esperado correcto:** `200 OK` con `token`, `expiraEn`, `rol` y `usuarioId`.

**Esperado incorrecto:** `401` con mensaje genérico. Repetir 5 veces con contraseña errónea bloquea la cuenta durante 5 minutos.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 4 — Perfil sin token

| Campo           | Detalle                                       |
|-----------------|-----------------------------------------------|
| **Dónde**       | Swagger Usuarios o Postman                    |
| **Enlace**      | `GET https://localhost:7152/api/perfiles/me`  |
| **Qué valida**  | La ruta está protegida con JWT                |

**Esperado:** `401 Unauthorized`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 5 — Perfil propio, ajeno y listado

| Campo           | Detalle                                               |
|-----------------|-------------------------------------------------------|
| **Dónde**       | Swagger Usuarios o Postman                            |
| **Qué valida**  | Un Cliente solo ve lo suyo; un Administrador ve todo  |

| Prueba                | Enlace                              | Cabecera                | Esperado                |
|-----------------------|-------------------------------------|-------------------------|-------------------------|
| Perfil propio         | `GET /api/perfiles/me`              | `Bearer {{jwtCliente}}` | `200` con sus datos     |
| Perfil ajeno          | `GET /api/perfiles/{otroUsuarioId}` | `Bearer {{jwtCliente}}` | `403 Forbidden`         |
| Listado como Cliente  | `GET /api/perfiles`                 | `Bearer {{jwtCliente}}` | `403 Forbidden`         |
| Listado como Admin    | `GET /api/perfiles`                 | `Bearer {{jwtAdmin}}`   | `200` con la lista      |
| Actualizar perfil     | `PUT /api/perfiles/me`              | `Bearer {{jwtCliente}}` | `204` y correo de aviso |

Body para actualizar:

```json
{
  "nombre": "Andres Aldean Actualizado",
  "telefono": "0987654321",
  "ciudad": "Quito"
}
```

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 6 — Administración de roles y estado

| Campo           | Detalle                                                                     |
|-----------------|-----------------------------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                                                      |
| **Qué valida**  | Cambio persistido de rol y estado, con protección del último administrador  |

Listar:

`GET https://localhost:7151/api/auth/usuarios` con `Bearer {{jwtAdmin}}` → `200`.

Cambiar rol:

`PATCH https://localhost:7151/api/auth/usuarios/{usuarioId}/roles`

```json
{ "rol": "Administrador" }
```

Cambiar estado:

`PATCH https://localhost:7151/api/auth/usuarios/{usuarioId}/estado`

```json
{ "activo": false }
```

**Esperado:** `204 No Content`. Con `activo: false`, el login devuelve `401` y el JWT anterior deja de ser válido en `Auth.Api`. Volver a `true` para continuar.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 7 — Ingreso con Google

| Campo             | Detalle                                                                                             |
|-------------------|-----------------------------------------------------------------------------------------------------|
| **Dónde**         | **Navegador**, no Postman ni Swagger                                                                |
| **Enlace**        | `https://localhost:7151/api/auth/google-login`                                                      |
| **Alternativa**   | `https://localhost:7151/` y pulsar el botón                                                         |
| **Qué valida**    | id_token validado en servidor, `email_verified`, vinculación por `sub`, rol `Cliente` y JWT propio  |

**Resultado real obtenido:**

- Usuario: `andresaldean.info@gmail.com`
- Rol local: `Cliente`
- JWT emitido por `Auth.Api`

**Evidencia:** capturar la página “Ingreso con Google correcto”. Para revisar los claims, decodifica el JWT localmente en Postman; no lo pegues en sitios públicos.

Si el correo ya existe como cuenta local pero el `sub` es nuevo, se crea una cuenta `Cliente` distinta con alias `usuario+googleXXXXXXXXXX@dominio`, sin vincular automáticamente.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 8 — Google sin id_token válido

| Campo           | Detalle                                                   |
|-----------------|-----------------------------------------------------------|
| **Dónde**       | Navegador                                                 |
| **Enlace**      | `https://localhost:7151/api/auth/google-callback`         |
| **Qué valida**  | El callback directo, sin la cookie externa, no emite JWT  |

**Esperado:** página `401` con “Google no autorizado”. No debe aparecer un token.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 9 — Recuperación de contraseña

| Campo           | Detalle                                                           |
|-----------------|-------------------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman + Gmail                                    |
| **Enlace**      | `POST https://localhost:7151/api/auth/forgot-password`            |
| **Qué valida**  | Respuesta genérica y correo real enviado por `Notificaciones.Api` |

```json
{ "correo": "cliente1@ejemplo.com" }
```

**Esperado:** `202 Accepted` con “Si la cuenta existe, se ha enviado un enlace de recuperación.”

**Evidencia:** correo en `andresaldean11@gmail.com` con asunto “Restablece tu contraseña”. El token del enlace se copia solo al environment local de Postman.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 10 — Restablecer contraseña

| Campo           | Detalle                                                                         |
|-----------------|---------------------------------------------------------------------------------|
| **Dónde**       | Navegador + Swagger/Postman                                                     |
| **Enlace**      | El del correo: `https://localhost:7151/reset-password.html?token=...&email=...` |
| **Qué valida**  | Token de un solo uso hasheado por Identity                                      |

En la página, completa la nueva contraseña o envía:

`POST https://localhost:7151/api/auth/reset-password`

```json
{
  "correo": "cliente1@ejemplo.com",
  "token": "{{resetToken}}",
  "nuevaPassword": "Clave456*",
  "confirmarPassword": "Clave456*"
}
```

**Esperado:** `204 No Content`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 11 — Token reutilizado o vencido

| Campo           | Detalle                                                     |
|-----------------|-------------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                                      |
| **Enlace**      | `POST https://localhost:7151/api/auth/reset-password`       |
| **Qué valida**  | El mismo token no sirve dos veces y vence a los 30 minutos  |

Repite el body del caso 10 con el mismo token.

**Esperado:** `400 Bad Request` con “El enlace no es válido, venció o ya fue usado.”

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 12 — Caída de Usuarios.Api

| Campo           | Detalle                                         |
|-----------------|-------------------------------------------------|
| **Dónde**       | Visual Studio o Terminal + Postman + SQL Server |
| **Enlace**      | `POST https://localhost:7151/api/auth/register` |
| **Qué valida**  | Compensación: no queda cuenta activa incompleta |

1. Detén `Usuarios.Api`.
2. Ejecuta el registro con un correo nuevo.
3. Verifica la respuesta y la BD.

**Esperado:** error controlado `502/503` genérico y `Activo = 0` o identidad eliminada en `AA01AuthDB`. Reinicia `Usuarios.Api`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 13 — Caída de Notificaciones.Api

| Campo           | Detalle                                                         |
|-----------------|-----------------------------------------------------------------|
| **Dónde**       | Visual Studio o Terminal + Postman + logs                       |
| **Enlace**      | `POST https://localhost:7151/api/auth/forgot-password`          |
| **Qué valida**  | La recuperación no revela si la cuenta existe ni filtra tokens  |

1. Detén `Notificaciones.Api`.
2. Ejecuta el caso 9.
3. Revisa el log de `Auth.Api`.

**Esperado:** `202` genérico, fallo registrado internamente y ningún token en logs ni en `AA01NotificacionesDB`. Reinicia `Notificaciones.Api`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 14 — Timeout del HttpClient

| Campo           | Detalle                                                             |
|-----------------|---------------------------------------------------------------------|
| **Dónde**       | Postman + log de `Auth.Api`                                         |
| **Enlace**      | `POST https://localhost:7151/api/auth/forgot-password?delay=10000`  |
| **Qué valida**  | `TaskCanceledException` a los 5 s y ausencia de 504 artificial      |

Usa el mismo body del caso 9.

**Esperado:** `202` en unos 5 segundos y `TaskCanceledException` en el log de `Auth.Api`.

Complemento: `POST https://localhost:7153/api/notificaciones/envios?delay=10000` con `X-Service-Key` devuelve `202` tras 10 s; confirma que el retardo solo existe en Development.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 15 — Notificaciones sin API key

| Campo           | Detalle                                                 |
|-----------------|---------------------------------------------------------|
| **Dónde**       | Swagger Notificaciones o Postman                        |
| **Enlace**      | `POST https://localhost:7153/api/notificaciones/envios` |
| **Qué valida**  | El endpoint interno no es público                       |

```json
{
  "para": "andresaldean11@gmail.com",
  "asunto": "Prueba sin autorizacion",
  "plantilla": "ConfirmacionRegistro",
  "datos": { "nombre": "Andres" }
}
```

**Esperado sin cabecera:** `401 Unauthorized`.  
**Esperado con `X-Service-Key`:** `202 Accepted` con `envioId` y `estado`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## Caso 16 — Cambiar contraseña con la actual incorrecta

| Campo           | Detalle                                                   |
|-----------------|-----------------------------------------------------------|
| **Dónde**       | Swagger Auth o Postman                                    |
| **Enlace**      | `POST https://localhost:7151/api/auth/change-password`    |
| **Qué valida**  | No se puede cambiar la contraseña sin conocer la actual   |

```json
{
  "passwordActual": "Incorrecta123*",
  "nuevaPassword": "Clave789*",
  "confirmarPassword": "Clave789*"
}
```

**Esperado:** `400 Bad Request`. Con la contraseña actual correcta devuelve `204` y el JWT anterior queda invalidado por el cambio de `SecurityStamp`.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 5. Checklist de evidencias para la entrega

- [ ] Captura del swagger de cada API.
- [ ] Captura del registro `201` y del duplicado `400`.
- [ ] Captura del JWT de login local y del JWT de Google.
- [ ] Captura de la página “Ingreso con Google correcto”.
- [ ] Captura del `401` sin token y del `403` de perfil ajeno.
- [ ] Captura del correo de bienvenida y del correo de recuperación en Gmail.
- [ ] Captura del `204` del reset y del `400` al reutilizar el token.
- [ ] Captura del log con `TaskCanceledException` del caso 14.
- [ ] Captura del `401` sin `X-Service-Key`.
- [ ] Colección y environment de Postman sin secretos.

> Nunca subas el JWT, el token de recuperación, el `Client secret` ni la contraseña de aplicación de Gmail. Las capturas deben mostrar los códigos de respuesta, no credenciales vigentes.

---------------------------------------------------------------------------------------------------------------------------------------------------------------------------
