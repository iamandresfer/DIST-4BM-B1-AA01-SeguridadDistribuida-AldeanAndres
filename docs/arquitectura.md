# Arquitectura AA01 - Seguridad distribuida

```mermaid
flowchart LR
    N[ navegador ] -->|botón Ingresar con Google| A
    N -->|abrir enlace de recuperación| A
    P[ Postman / Swagger ] --> A
    P --> U
    P --> F

    G[ Google OpenID Connect ] -->|id_token| A
    M[ Gmail SMTP 587 ] --> F

    subgraph AA01
      A[ Auth.Api<br/>7151 / 5151 ]
      U[ Usuarios.Api<br/>7152 / 5152 ]
      F[ Notificaciones.Api<br/>7153 / 5153 ]
    end

    A -->|IHttpClientFactory<br/>POST /api/perfiles/interno| U
    A -->|IHttpClientFactory<br/>POST /api/notificaciones/envios| F
    U -.->|opcional: aviso de cambio| F

    A --> AD[(AA01AuthDB<br/>Identity + roles + tokens)]
    U --> UD[(AA01UsuariosDB<br/>Perfiles)]
    F --> FD[(AA01NotificacionesDB<br/>EnviosCorreo)]

    AD -. UsuarioId compartido, sin FK .-> UD
```

## Flujo de registro (compensación)

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as Auth.Api
    participant U as Usuarios.Api
    participant N as Notificaciones.Api

    C->>A: POST /api/auth/register
    A->>A: crea identidad inactiva + rol Cliente
    A->>U: POST /api/perfiles/interno (X-Service-Key)
    alt perfil creado
        U-->>A: 201
        A->>A: Activo = true
        A->>N: POST /api/notificaciones/envios
        N-->>A: 202 (o fallo registrado)
        A-->>C: 201 Registro exitoso
    else falla Usuarios.Api
        U-->>A: error / timeout
        A->>A: elimina identidad (compensación)
        A-->>C: 502 genérico (sin cuenta activa)
    end
```

## Flujo de recuperación

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as Auth.Api
    participant N as Notificaciones.Api
    participant G as Gmail

    C->>A: POST /api/auth/forgot-password
    A->>A: genera token one-time de Identity
    A->>N: POST /api/notificaciones/envios (enlace)
    N->>G: SMTP real
    N-->>A: 202
    A-->>C: 202 genérico (no revela si existe)
    C->>A: abre reset-password.html?token=...
    C->>A: POST /api/auth/reset-password
    A-->>C: 204 / 400 si vencido o reutilizado
```

## Notas

- Las tres APIs son procesos independientes; no comparten `DbContext`.
- La comunicación es HTTP/JSON con `IHttpClientFactory`, `BaseAddress` y `Timeout` explícitos.
- AD01 (`Catalogo.Api`, `Inventario.Api`, `Pedidos.Api`) es una solución **separada** y no se modifica; comparte solo el contexto de negocio.
