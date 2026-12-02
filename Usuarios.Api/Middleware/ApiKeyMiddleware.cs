using System.Security.Cryptography;

namespace Usuarios.Api.Middleware
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string _expectedKey;

        public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _expectedKey = configuration["InternalApi:ApiKey"] ?? string.Empty;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var ruta = context.Request.Path.Value ?? string.Empty;

            if (ruta.StartsWith("/api/perfiles/interno", StringComparison.OrdinalIgnoreCase))
            {
                var recibida = context.Request.Headers["X-Service-Key"].FirstOrDefault();

                if (string.IsNullOrEmpty(recibida) ||
                    string.IsNullOrEmpty(_expectedKey) ||
                    !CryptographicOperations.FixedTimeEquals(
                        System.Text.Encoding.UTF8.GetBytes(recibida),
                        System.Text.Encoding.UTF8.GetBytes(_expectedKey)))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new { mensaje = "No autorizado." });
                    return;
                }
            }

            await _next(context);
        }
    }
}
