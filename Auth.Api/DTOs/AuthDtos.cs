using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class RegisterDto
    {
        [Required, StringLength(150, MinimumLength = 2)]
        public string Nombre { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string Correo { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;

        [Required, Compare(nameof(Password))]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        [Required, EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class ForgotPasswordDto
    {
        [Required, EmailAddress]
        public string Correo { get; set; } = string.Empty;
    }

    public class ResetPasswordDto
    {
        [Required, EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 8)]
        public string NuevaPassword { get; set; } = string.Empty;

        [Required, Compare(nameof(NuevaPassword))]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }

    public class ChangePasswordDto
    {
        [Required]
        public string PasswordActual { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 8)]
        public string NuevaPassword { get; set; } = string.Empty;

        [Required, Compare(nameof(NuevaPassword))]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }

    public class CambiarRolDto
    {
        [Required]
        public string Rol { get; set; } = string.Empty;
    }

    public class CambiarEstadoDto
    {
        public bool Activo { get; set; }
    }
}
