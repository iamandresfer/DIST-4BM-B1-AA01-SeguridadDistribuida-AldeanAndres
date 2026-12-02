using System.Net.Http.Json;
using Usuarios.Api.DTOs;

namespace Usuarios.Api.Services
{
    public class NotificacionesClient
    {
        private readonly HttpClient _http;

        public NotificacionesClient(HttpClient http, IConfiguration configuration)
        {
            _http = http;
            _http.DefaultRequestHeaders.Add("X-Service-Key", configuration["InternalApi:ApiKey"] ?? string.Empty);
        }

        public async Task AvisarCambioAsync(string correo, string nombre)
        {
            var envio = new EnvioDto
            {
                Para = correo,
                Asunto = "Se actualizó su perfil",
                Plantilla = "PerfilActualizado",
                Datos = new Dictionary<string, string> { ["nombre"] = nombre }
            };

            var response = await _http.PostAsJsonAsync("api/notificaciones/envios", envio);
            response.EnsureSuccessStatusCode();
        }
    }
}
