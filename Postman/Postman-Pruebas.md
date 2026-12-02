# Guia de pruebas en Postman — AA01 Seguridad Distribuida

Coleccion: `Postman/AA01-SeguridadDistribuida.postman_collection.json`
Environment: `Postman/AA01-SeguridadDistribuida.postman_environment.json`

Bodies JSON listos para pegar en **Postman**. Los `GET` y `DELETE` no llevan body.
Las variables `{{...}}` se definen en el environment. **Los valores sensibles se completan solo en la copia local** y nunca se suben al repositorio.

## Variables de entorno (sin secretos)

| Variable | Valor de ejemplo | Observacion |
|----------|------------------|-------------|
| `authUrl` | `https://localhost:7151` | Swagger en `/swagger/index.html` |
| `usuariosUrl` | `https://localhost:7152` | Swagger en `/swagger/index.html` |
| `notificacionesUrl` | `https://localhost:7153` | Swagger en `/swagger/index.html` |
| `adminCorreo` | `admin@aa01.local` | Administrador inicial creado por script SQL |
| `clienteCorreo` | `cliente1@ejemplo.com` | Se crea en el caso 1 |
| `serviceKey` | *(vacío)* | Completar localmente desde User Secrets |
| `jwtCliente`, `jwtAdmin`, `usuarioId`, `resetToken` | *(vacío)* | Se llenan con los scripts de prueba |

## Cabeceras habituales

| Cabecera | Cuando se usa |
|----------|---------------|
| `Content-Type: application/json` | Toda peticion con body |
| `Authorization: Bearer {{jwtCliente}}` | Rutas de perfil propio |
| `Authorization: Bearer {{jwtAdmin}}` | Rutas de administracion |
| `X-Service-Key: {{serviceKey}}` | Llamadas internas a Notificaciones.Api |

> En Postman conviene poner `Authorization` a nivel de carpeta y sobreescribirla donde haga falta.

## Orden recomendado de ejecucion (casos 1-16)

1. **Auth.Api:** registrar Cliente (1), repetir registro (2), login correcto/erroneo (3).
2. **Usuarios.Api:** perfil sin token (4), perfil ajeno y ruta admin (5).
3. **Auth.Api:** el Administrador modifica rol/estado (6).
4. **Navegador:** Google OIDC (7 y 8). No se prueba en Postman.
5. **Auth.Api + Gmail:** solicitar recuperacion (9), abrir enlace y restablecer (10), reutilizar/vencer token (11).
6. **Fallas:** detener Usuarios.Api (12), detener Notificaciones.Api (13), latencia mayor al timeout (14), Notificaciones sin API key (15), cambiar contraseña con la actual incorrecta (16).

---

# 1. Auth.Api

Swagger: `https://localhost:7151/swagger/index.html`

## 1.1 Registro — `POST {{authUrl}}/api/auth/register`

### POST (crear Cliente)

```json
{
  "nombre": "Andres Aldean",
  "correo": "{{clienteCorreo}}",
  "password": "Clave123*",
  "confirmarPassword": "Clave123*"
}
```

### Script de prueba (Tests)

```javascript
pm.test("201 Created", () => pm.response.to.have.status(201));
const body = pm.response.json();
pm.expect(body.usuarioId).to.be.a("string");
pm.environment.set("usuarioId", body.usuarioId);
```

### Respuesta esperada

`201 Created` con `{ "usuarioId": "<guid>", "correo": "...", "rol": "Cliente", "mensaje": "Registro exitoso. Revise su correo." }`.
Duplicado o datos invalidos: `400`. Si `Usuarios.Api` esta detenida: `502/503` generico y la cuenta **no queda activa** (caso 12).

---

## 1.2 Login local — `POST {{authUrl}}/api/auth/login`

### POST (correcto)

```json
{
  "correo": "{{clienteCorreo}}",
  "password": "Clave123*"
}
```

### Script de prueba (Tests)

```javascript
pm.test("200 OK y JWT", () => {
  pm.response.to.have.status(200);
  pm.expect(pm.response.json().token).to.be.a("string");
});
pm.environment.set("jwtCliente", pm.response.json().token);
```

Repetir con `adminCorreo` y su contraseña del seeding para llenar `jwtAdmin`.

### Respuesta esperada

`200 OK` con `{ "token": "...", "expiraEn": "...", "rol": "Cliente", "usuarioId": "..." }`.
Credenciales erroneas: `401` con mensaje generico. Tras 5 fallos: cuenta bloqueada (caso 3).

---

## 1.3 Recuperacion — `POST {{authUrl}}/api/auth/forgot-password`

### POST (generico)

```json
{
  "correo": "{{clienteCorreo}}"
}
```

### Respuesta esperada

Siempre `202 Accepted`, tanto si el correo existe como si no:

```json
{ "mensaje": "Si la cuenta existe, se ha enviado un enlace de recuperacion." }
```

El token **no aparece** en la respuesta ni en logs. Se copia del enlace recibido en Gmail y se pone en `resetToken` solo en el environment local. Si `Notificaciones.Api` esta detenida: `202` generico + fallo registrado internamente (caso 13). Para provocar el timeout en Development, usar `POST {{authUrl}}/api/auth/forgot-password?delay=10000` con el mismo body; Auth.Api responde `202` y registra `TaskCanceledException` (caso 14a).

---

## 1.4 Restablecer — `POST {{authUrl}}/api/auth/reset-password`

### POST (con token del correo)

```json
{
  "correo": "{{clienteCorreo}}",
  "token": "{{resetToken}}",
  "nuevaPassword": "Clave456*",
  "confirmarPassword": "Clave456*"
}
```

### Respuesta esperada

`204 No Content` (o `200` con mensaje). Token vencido, alterado o reutilizado: `400` (caso 11). Despues de esto el login con `Clave123*` debe fallar y con `Clave456*` debe dar `200` (caso 10).

---

## 1.5 Cambiar contraseña — `POST {{authUrl}}/api/auth/change-password`

### POST (autenticado)

```json
{
  "passwordActual": "Clave456*",
  "nuevaPassword": "Clave789*",
  "confirmarPassword": "Clave789*"
}
```

Cabecera: `Authorization: Bearer {{jwtCliente}}`.

### Respuesta esperada

`204 No Content`. Con `passwordActual` incorrecta: `400` y el hash **no cambia** (caso 16).

---

## 1.6 Administracion — `{{authUrl}}/api/auth`

### GET listar usuarios

`GET {{authUrl}}/api/auth/usuarios` con `Authorization: Bearer {{jwtAdmin}}` → `200` con arreglo de usuarios. Sin token `401`; con `jwtCliente` `403`.

### PATCH cambiar rol

`PATCH {{authUrl}}/api/auth/usuarios/{{usuarioId}}/roles` con `jwtAdmin`:

```json
{ "rol": "Administrador" }
```

### PATCH habilitar/deshabilitar

`PATCH {{authUrl}}/api/auth/usuarios/{{usuarioId}}/estado` con `jwtAdmin`:

```json
{ "activo": false }
```

### Respuesta esperada

`204 No Content` o `200` con el estado nuevo. No se puede desactivar al ultimo administrador activo: `400`. El cambio se aplica al siguiente login (JWT vigente 15 min).

---

# 2. Usuarios.Api

Swagger: `https://localhost:7152/swagger/index.html`

## 2.1 Perfil propio — `{{usuariosUrl}}/api/perfiles/me`

### GET (consultar)

`GET {{usuariosUrl}}/api/perfiles/me` con `Authorization: Bearer {{jwtCliente}}`.

```javascript
pm.test("200 y perfil propio", () => {
  pm.response.to.have.status(200);
  pm.expect(pm.response.json().usuarioId).to.eql(pm.environment.get("usuarioId"));
});
```

Sin token o con JWT vencido: `401` (caso 4). Con el `usuarioId` de otro en la ruta: `403` (caso 5).

### PUT (modificar)

```json
{
  "nombre": "Andres Aldean Actualizado",
  "telefono": "0987654321",
  "ciudad": "Quito"
}
```

Cabecera: `Authorization: Bearer {{jwtCliente}}`. No se puede enviar `correo` ni `rol` desde este endpoint. Respuesta: `204` o `200` con el perfil actualizado.

## 2.2 Listado — `GET {{usuariosUrl}}/api/perfiles`

Solo `Authorization: Bearer {{jwtAdmin}}` → `200`. Con `jwtCliente` → `403` (caso 5).

---

# 3. Notificaciones.Api

Swagger: `https://localhost:7153/swagger/index.html`

## 3.1 Envio interno — `POST {{notificacionesUrl}}/api/notificaciones/envios`

### POST (llamada de servicio)

Cabeceras: `Content-Type: application/json` y `X-Service-Key: {{serviceKey}}`.

```json
{
  "para": "{{clienteCorreo}}",
  "asunto": "Bienvenida a AA01",
  "plantilla": "ConfirmacionRegistro",
  "datos": { "nombre": "Andres Aldean" }
}
```

### Respuesta esperada

`202 Accepted` con `{ "envioId": "<guid>", "estado": "Enviado" }`.
**Sin `X-Service-Key`:** `401` (caso 15). El retardo `?delay=10000` directo solo demuestra la latencia del servicio (caso 14b); el timeout del `HttpClient` se provoca desde `POST {{authUrl}}/api/auth/forgot-password?delay=10000` (caso 14a).

> El token de recuperacion **nunca** se guarda en `NotificacionesDB` ni en logs; el enlace se arma en Auth.Api y se pasa ya compuesto en `datos.enlace`.

## 3.2 Consulta de envios — `GET {{notificacionesUrl}}/api/notificaciones/envios`

Solo credencial de servicio → `200` con el historial de `EnviosCorreo` (estado y fecha; sin tokens).

---

# 4. Casos de falla y evidencias

| Caso | Accion en Postman / entorno | Resultado esperado |
|------|-----------------------------|--------------------|
| 12 | Detener `Usuarios.Api` y ejecutar 1.1 | Error controlado; cuenta no queda activa incompleta |
| 13 | Detener `Notificaciones.Api` y ejecutar 1.3 | `202` generico; sin token en respuesta ni logs |
| 14a | `POST {{authUrl}}/api/auth/forgot-password?delay=10000` | `202` generico; en el log de Auth.Api aparece `TaskCanceledException` (timeout de 5 s), no un 504 artificial |
| 14b | `POST {{notificacionesUrl}}/api/notificaciones/envios?delay=10000` | `202` tras 10 s: confirma que el retardo solo existe en Development |
| 15 | Quitar `X-Service-Key` | `401`, endpoint bloqueado |
| 7-8 | Navegador: boton "Ingresar con Google" | JWT local con rol Cliente; token Google invalido no emite JWT |

La coleccion incluye scripts para encadenar `usuarioId`, `jwtCliente` y `jwtAdmin`. Para limpiar, ejecutar los scripts SQL de limpieza o borrar las BDs y volver a crearlas; no dejar tokens activos en el environment versionado.

---

# 5. Ejemplos de respuesta esperada

## Registro correcto (201)

```json
{
  "usuarioId": "3f1c9d2e-6b4a-4c81-9f2e-1a5d7c0b3e44",
  "correo": "cliente1@ejemplo.com",
  "rol": "Cliente",
  "mensaje": "Registro exitoso. Revise su correo."
}
```

## Login correcto (200)

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiraEn": "2026-11-26T15:30:00Z",
  "rol": "Cliente",
  "usuarioId": "3f1c9d2e-6b4a-4c81-9f2e-1a5d7c0b3e44"
}
```

## Error de validacion (400)

```json
{ "errores": ["La contraseña debe tener al menos 8 caracteres.", "Las contraseñas no coinciden."] }
```

## Sin autenticacion (401) / sin permiso (403)

```json
{ "mensaje": "No autorizado." }
```

```json
{ "mensaje": "No tiene permiso para este recurso." }
```

## Recuperacion generica (202)

```json
{ "mensaje": "Si la cuenta existe, se ha enviado un enlace de recuperacion." }
```
