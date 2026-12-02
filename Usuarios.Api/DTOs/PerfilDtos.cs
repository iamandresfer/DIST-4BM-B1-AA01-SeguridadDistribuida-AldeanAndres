using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs
{
    public class PerfilCreateDto
    {
        public Guid UsuarioId { get; set; }

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string Correo { get; set; } = string.Empty;
    }

    public class PerfilUpdateDto
    {
        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Telefono { get; set; }

        [StringLength(100)]
        public string? Ciudad { get; set; }
    }

    public class EnvioDto
    {
        public string Para { get; set; } = string.Empty;
        public string Asunto { get; set; } = string.Empty;
        public string Plantilla { get; set; } = string.Empty;
        public Dictionary<string, string> Datos { get; set; } = new();
    }
}
