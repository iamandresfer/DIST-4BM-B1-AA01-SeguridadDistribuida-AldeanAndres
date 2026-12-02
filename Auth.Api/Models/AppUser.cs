using Microsoft.AspNetCore.Identity;

namespace Auth.Api.Models
{
    public class AppUser : IdentityUser<Guid>
    {
        public AppUser()
        {
            LockoutEnabled = true;
            FechaCreacion = DateTime.UtcNow;
        }

        public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; }
    }
}
