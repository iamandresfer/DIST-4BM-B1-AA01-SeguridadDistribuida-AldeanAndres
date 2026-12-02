using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs
{
    public class EnvioDto
    {
        [Required, EmailAddress, StringLength(256)]
        public string Para { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Plantilla { get; set; } = string.Empty;

        public Dictionary<string, string> Datos { get; set; } = new();
    }
}
