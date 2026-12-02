using System.Net.Http.Json;
using Auth.Api.DTOs;
using Microsoft.AspNetCore.Hosting;

namespace Auth.Api.Services
{
    public class NotificacionesClient
    {
        private readonly HttpClient _http;
        private readonly IWebHostEnvironment _environment;

        public NotificacionesClient(HttpClient http, IConfiguration configuration, IWebHostEnvironment environment)
        {
            _http = http;
            _environment = environment;
            _http.DefaultRequestHeaders.Add("X-Service-Key", configuration["InternalApi:ApiKey"] ?? string.Empty);
        }

        public async Task EnviarAsync(EnvioDto envio, int delay = 0)
        {
            var url = "api/notificaciones/envios";

            // Hook exclusivo de Development para demostrar el timeout del HttpClient.
            if (_environment.IsDevelopment() && delay > 0)
                url += $"?delay={Math.Clamp(delay, 0, 60000)}";

            var response = await _http.PostAsJsonAsync(url, envio);

            if (!response.IsSuccessStatusCode)
            {
                var detalle = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException(
                    $"Notificaciones.Api devolvió {(int)response.StatusCode}. {detalle}");
            }
        }
    }
}
