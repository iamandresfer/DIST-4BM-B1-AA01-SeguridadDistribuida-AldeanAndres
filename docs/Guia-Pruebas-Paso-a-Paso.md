# Guía de Pruebas Paso a Paso — AA01 Seguridad Distribuida

Esta guía es un **guion lineal** para ejecutar y demostrar los **16 casos de prueba** de [AA01_Autenticacion_Seguridad_Distribuida.pdf](../AA01_Autenticacion_Seguridad_Distribuida.pdf) sin bloquear tu cuenta a mitad del recorrido.

> **Nota sobre correos:** Gmail permite usar alias con `+` (por ejemplo, `andresaldean11+cliente1@gmail.com`). Para el sistema es un correo único en base de datos, pero **todos los correos llegan a tu bandeja real** (`andresaldean11@gmail.com`). Así puedes demostrar envíos reales en los casos 1, 5, 9 y 10.

---

## Bloque 0 — Preparación (antes de empezar)

1. Verifica que SQL Server esté encendido y existan las 3 bases de datos (`AA01AuthDB`, `AA01UsuariosDB`, `AA01NotificacionesDB`).
2. Arranca las **3 APIs con el perfil `https`** (desde Visual Studio con inicio múltiple o 3 terminales):
   - `Auth.Api`: `https://localhost:7151` → [Swagger Auth](https://localhost:7151/swagger/index.html)
   - `Usuarios.Api`: `https://localhost:7152` → [Swagger Usuarios](https://localhost:7152/swagger/index.html)
   - `Notificaciones.Api`: `https://localhost:7153` → [Swagger Notificaciones](https://localhost:7153/swagger/index.html)
3. Ten abierto en tu navegador:
   - Tu bandeja de [Gmail](https://mail.google.com) (`andresaldean11@gmail.com`).
   - Un bloc de notas temporal para ir pegando 3 valores mientras pruebas:
     - `usuarioIdCliente`
     - `jwtCliente`
     - `jwtAdmin`

> **Tip en Swagger:** Cuando un paso pida autorización, haz clic en el botón **`Authorize`** (candado arriba a la derecha), pega el token (o `Bearer <token>` si el cuadro lo pide) y pulsa **Authorize**. Recuerda cerrar sesión (`Logout` en el mismo candado) cuando cambies de usuario o pruebes un `401`.

---

## Bloque 1 — Registro y Login local (Casos 1, 2 y 3a)

### Paso 1.1 — Registrar un Cliente válido (Caso 1)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/register`
- **Body:**
```json
{
  "nombre": "Andres Cliente",
  "correo": "andresaldean11+cliente1@gmail.com",
  "password": "Clave123*",
  "confirmarPassword": "Clave123*"
}
```
- **Qué debes ver:**
  - `201 Created` con `usuarioId`, `correo`, `rol: "Cliente"`.
  - **Guarda el `usuarioId`** como `usuarioIdCliente`.
  - **Evidencia extra:** en unos segundos llegará el correo **"Bienvenida a AA01"** a tu Gmail.

### Paso 1.2 — Rechazar correo duplicado (Caso 2)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/register`
- **Body:** el mismo del Paso 1.1.
- **Qué debes ver:** `400 Bad Request` (`"El correo ya está registrado."`).

### Paso 1.3 — Login local correcto del Cliente (Caso 3 - parte correcta)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/login`
- **Body:**
```json
{
  "correo": "andresaldean11+cliente1@gmail.com",
  "password": "Clave123*"
}
```
- **Qué debes ver:** `200 OK` con `token`, `expiraEn`, `rol: "Cliente"`, `usuarioId`.
- **Guarda el `token`** como `jwtCliente`.

---

## Bloque 2 — Perfiles, Autorización y Administración (Casos 4, 5 y 6)

### Paso 2.1 — Consultar perfil sin token (Caso 4)
- **Dónde:** Swagger `Usuarios.Api` → `GET /api/perfiles/me` *(sin usar `Authorize`)*.
- **Qué debes ver:** `401 Unauthorized`.

### Paso 2.2 — Consultar y actualizar perfil propio como Cliente (Caso 5a)
- **Dónde:** Swagger `Usuarios.Api` → pulsa **`Authorize`** y pega `jwtCliente`.
1. Ejecuta `GET /api/perfiles/me` → **Esperado:** `200 OK` con tus datos.
2. Ejecuta `PUT /api/perfiles/me` con:
```json
{
  "nombre": "Andres Cliente Editado",
  "telefono": "0987654321",
  "ciudad": "Quito"
}
```
- **Qué debes ver:** `204 No Content` y te llegará un correo de aviso de modificación a Gmail.

### Paso 2.3 — Intentar acceder a perfil ajeno o listado como Cliente (Caso 5b)
- **Dónde:** Swagger `Usuarios.Api` *(manteniendo `jwtCliente` en `Authorize`)*.
1. Ejecuta `GET /api/perfiles` → **Esperado:** `403 Forbidden`.
2. Ejecuta `GET /api/perfiles/00000000-0000-0000-0000-000000000001` (cualquier GUID distinto al tuyo) → **Esperado:** `403 Forbidden`.

### Paso 2.4 — Login como Administrador (preparación para Casos 5c y 6)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/login`
- **Body:**
```json
{
  "correo": "admin@aa01.local",
  "password": "<tu SeedAdmin:Password en User Secrets>"
}
```
- **Qué debes ver:** `200 OK` con `rol: "Administrador"`.
- **Guarda el `token`** como `jwtAdmin`.

### Paso 2.5 — Listar perfiles como Administrador (Caso 5c)
- **Dónde:** Swagger `Usuarios.Api` → cambia el `Authorize` a `jwtAdmin`.
- Ejecuta `GET /api/perfiles` → **Esperado:** `200 OK` con la lista de perfiles.

### Paso 2.6 — Administrar usuarios, roles y estado (Caso 6)
- **Dónde:** Swagger `Auth.Api` → pulsa **`Authorize`** y pega `jwtAdmin`.
- 
1. Ejecuta `GET /api/auth/usuarios` → **Esperado:** `200 OK` (lista de cuentas con sus roles).

2. **Cambiar rol:** Ejecuta `PATCH /api/auth/usuarios/{usuarioIdCliente}/roles` con:
   ```json
   { "rol": "Administrador" }
   ```
   **Esperado:** `204 No Content`. Luego regrésalo a `"Cliente"` con el mismo endpoint.

3. **Desactivar cuenta:** Ejecuta `PATCH /api/auth/usuarios/{usuarioIdCliente}/estado` con:

   ```json
   { "activo": false }
   ```
   **Esperado:** `204 No Content`.

4. **Verificar rechazo:** Intenta `POST /api/auth/login` con `andresaldean11+cliente1@gmail.com` y `Clave123*` → **Esperado:** `401 Unauthorized`.

5. **IMPORTANTE — Reactivar cuenta:** Ejecuta `PATCH /api/auth/usuarios/{usuarioIdCliente}/estado` con:
   ```json
   { "activo": true }
   ```
   *(Así la cuenta queda lista para los bloques siguientes).*

---

## Bloque 3 — Login erróneo y bloqueo por intentos fallidos (Caso 3b)

> Usaremos una cuenta aparte para no bloquear `cliente1` durante 5 minutos.

1. Registra rápido en `POST /api/auth/register`:
   ```json
   {
     "nombre": "Usuario Bloqueo",
     "correo": "andresaldean11+bloqueo@gmail.com",
     "password": "Clave123*",
     "confirmarPassword": "Clave123*"
   }
   ```
2. Ejecuta **5 veces seguidas** `POST /api/auth/login` con contraseña incorrecta:
   ```json
   {
     "correo": "andresaldean11+bloqueo@gmail.com",
     "password": "Incorrecta999*"
   }
   ```
   **Esperado:** `401 Unauthorized` con mensaje genérico `"Credenciales inválidas."`.
3. Al **6.º intento**, ejecuta `POST /api/auth/login` con la contraseña **correcta** (`Clave123*`) → **Esperado:** sigue devolviendo `401 Unauthorized` porque la cuenta quedó bloqueada 5 minutos.

---

## Bloque 4 — Autenticación con Google / OpenID Connect (Casos 7 y 8)

> Estos dos casos se demuestran **en el Navegador**, no en Swagger ni Postman.

### Paso 4.1 — Inicio de sesión real con Google (Caso 7)
1. Abre en el navegador: `https://localhost:7151/`
2. Haz clic en **"Ingresar con Google"**.
3. Inicia sesión con una cuenta agregada en **Usuarios de prueba** de Google Cloud Console.
4. **Qué debes ver:** Página **"Ingreso con Google correcto"** con:
   - Tu correo de Google
   - `Rol local: Cliente`
   - El **Token JWT emitido por Auth.Api** en el recuadro.
   - *(Opcional: puedes copiar ese JWT y probar `GET /api/perfiles/me` en Swagger `Usuarios.Api` para demostrar que el JWT de Google sirve en las APIs internas).*

### Paso 4.2 — Rechazar acceso al callback sin flujo válido de Google (Caso 8)
1. En una pestaña del navegador abre directamente:
   `https://localhost:7151/api/auth/google-callback`
2. **Qué debes ver:** Página `401` con el título **"Google no autorizado"** y sin ningún JWT.

---

## Bloque 5 — Recuperación y cambio de contraseña con correo real (Casos 9, 10, 11 y 16)

### Paso 5.1 — Solicitar recuperación de contraseña (Caso 9)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/forgot-password`
- **Body:**
```json
{
  "correo": "andresaldean11+cliente1@gmail.com"
}
```
- **Qué debes ver:**
  - `202 Accepted` con `"Si la cuenta existe, se ha enviado un enlace de recuperación."`
  - En tu Gmail (`andresaldean11@gmail.com`) llegará el correo **"Restablece tu contraseña"** con un enlace.

### Paso 5.2 — Restablecer contraseña con el token del correo (Caso 10)
1. Haz clic en el enlace del correo (abrirá `https://localhost:7151/reset-password.html?token=...&email=...`).
   - **Copia el valor de `token=`** de la URL antes de enviarlo (lo necesitarás para el Caso 11).
2. Ingresa la nueva contraseña `Clave456*` (y confírmala) y envía el formulario.
   - **Esperado:** confirmación exitosa (`204 No Content`).
3. Verifica en Swagger `Auth.Api` (`POST /api/auth/login`) que `andresaldean11+cliente1@gmail.com` ahora entra con `Clave456*` → **Guarda el nuevo token** como `jwtCliente`.

### Paso 5.3 — Rechazar token reutilizado (Caso 11)
- **Dónde:** Swagger `Auth.Api` → `POST /api/auth/reset-password`
- **Body:** pega el mismo `token` que copiaste de la URL en el paso anterior (si viene codificado para URL con `%2F` o `%2B`, decodifícalo o usa el formulario de nuevo):
```json
{
  "correo": "andresaldean11+cliente1@gmail.com",
  "token": "PEGA_AQUI_EL_MISMO_TOKEN",
  "nuevaPassword": "Clave789*",
  "confirmarPassword": "Clave789*"
}
```
- **Qué debes ver:** `400 Bad Request` (`"El enlace no es válido, venció o ya fue usado."`).

### Paso 5.4 — Cambiar contraseña con contraseña actual incorrecta (Caso 16)
- **Dónde:** Swagger `Auth.Api` → `Authorize` con el nuevo `jwtCliente` del Paso 5.2 → `POST /api/auth/change-password`.
- **Body:**
```json
{
  "passwordActual": "ClaveIncorrecta999*",
  "nuevaPassword": "Clave789*",
  "confirmarPassword": "Clave789*"
}
```
- **Qué debes ver:** `400 Bad Request` (`"La contraseña actual es incorrecta o la nueva no cumple los requisitos."`).

---

## Bloque 6 — Fallos entre microservicios, Timeout y Seguridad Interna (Casos 12, 13, 14 y 15)

### Paso 6.1 — Caída de `Usuarios.Api` durante el registro (Caso 12)
1. **Detén `Usuarios.Api`** (deja `Auth.Api` y `Notificaciones.Api` corriendo).
2. En Swagger `Auth.Api`, ejecuta `POST /api/auth/register` con un correo nuevo:
```json
{
  "nombre": "Prueba Caida",
  "correo": "andresaldean11+caida@gmail.com",
  "password": "Clave123*",
  "confirmarPassword": "Clave123*"
}
```
3. **Qué debes ver:** `502 Bad Gateway` con mensaje controlado (`"No se pudo completar el registro. Intente nuevamente."`). En la tabla `AspNetUsers` de `AA01AuthDB`, la cuenta **no queda creada/activa** porque se compensó.
4. **Vuelve a iniciar `Usuarios.Api`.**

### Paso 6.2 — Caída de `Notificaciones.Api` durante recuperación (Caso 13)
1. **Detén `Notificaciones.Api`**.
2. En Swagger `Auth.Api`, ejecuta `POST /api/auth/forgot-password` con `andresaldean11+cliente1@gmail.com`.
3. **Qué debes ver:**
   - `202 Accepted` genérico (no revela si el correo existe ni devuelve ningún token).
   - En la consola/log de `Auth.Api` aparece el warning de fallo al enviar la recuperación, **sin imprimir el token**.
4. **Vuelve a iniciar `Notificaciones.Api`.**

### Paso 6.3 — Timeout de `HttpClient` (Caso 14)
1. Con las 3 APIs corriendo, ve a Swagger `Auth.Api` → `POST /api/auth/forgot-password`.
2. En el parámetro query **`delay`**, escribe **`10000`** (10 segundos) y envía el body con `andresaldean11+cliente1@gmail.com`.
3. **Qué debes ver:**
   - La petición responde `202 Accepted` alrededor de los **5 segundos** (no espera los 10 s).
   - En la consola de `Auth.Api` se registra la excepción **`TaskCanceledException`** (el `HttpClient` canceló la llamada al superar su `Timeout` de 5 s; no se genera un `504` artificial).

### Paso 6.4 — Proteger `Notificaciones.Api` contra acceso público (Caso 15)
1. Ve a Swagger `Notificaciones.Api` → `POST /api/notificaciones/envios` *(sin poner `Authorize`)*.
2. Envía:
```json
{
  "para": "andresaldean11@gmail.com",
  "asunto": "Prueba sin autorizacion",
  "plantilla": "ConfirmacionRegistro",
  "datos": { "nombre": "Andres" }
}
```
- **Qué debes ver:** `401 Unauthorized`.
3. *(Opcional)* Pulsa **`Authorize`** en Swagger `Notificaciones.Api`, pega el valor de `InternalApi:ApiKey` configurado en tus User Secrets y vuelve a enviar → **Esperado:** `202 Accepted`.
