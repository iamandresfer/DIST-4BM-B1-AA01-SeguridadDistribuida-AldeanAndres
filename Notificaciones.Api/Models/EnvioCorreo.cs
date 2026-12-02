using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.Models
{
    public class EnvioCorreo
    {
        [Key]
        public Guid Id { get; set; }

        [Required, StringLength(256)]
        public string Para { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [StringLength(100)]
        public string Plantilla { get; set; } = string.Empty;

        [StringLength(50)]
        public string Estado { get; set; } = "Pendiente";

        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaEnvio { get; set; }

        [StringLength(200)]
        public string? Error { get; set; }
    }
}
