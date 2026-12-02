using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.Models
{
    public class Perfil
    {
        [Key]
        public Guid UsuarioId { get; set; }

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(256)]
        public string Correo { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Telefono { get; set; }

        [StringLength(100)]
        public string? Ciudad { get; set; }

        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
    }
}
