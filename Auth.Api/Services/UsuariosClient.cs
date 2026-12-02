using System.Net.Http.Json;
using Auth.Api.DTOs;

namespace Auth.Api.Services
{
    public class UsuariosClient
    {
        private readonly HttpClient _http;

        public UsuariosClient(HttpClient http, IConfiguration configuration)
        {
            _http = http;
            _http.DefaultRequestHeaders.Add("X-Service-Key", configuration["InternalApi:ApiKey"] ?? string.Empty);
        }

        public async Task CreatePerfilAsync(PerfilCreateDto perfil)
        {
            var response = await _http.PostAsJsonAsync("api/perfiles/interno", perfil);

            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                return;

            if (!response.IsSuccessStatusCode)
            {
                var detalle = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException(
                    $"Usuarios.Api devolvió {(int)response.StatusCode}. {detalle}");
            }
        }
    }
}
