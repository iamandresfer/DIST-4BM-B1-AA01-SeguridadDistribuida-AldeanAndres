using Auth.Api.DTOs;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

namespace Auth.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<AppUser> _users;
        private readonly JwtTokenService _jwt;
        private readonly UsuariosClient _usuarios;
        private readonly NotificacionesClient _notificaciones;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<AppUser> users,
            JwtTokenService jwt,
            UsuariosClient usuarios,
            NotificacionesClient notificaciones,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _users = users;
            _jwt = jwt;
            _usuarios = usuarios;
            _notificaciones = notificaciones;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto, [FromQuery] int delay = 0)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            if (await _users.FindByEmailAsync(dto.Correo) is not null)
                return BadRequest(new { mensaje = "El correo ya está registrado." });

            var usuario = new AppUser
            {
                UserName = dto.Correo,
                Email = dto.Correo,
                Nombre = dto.Nombre,
                EmailConfirmed = true,
                Activo = false,
                FechaCreacion = DateTime.UtcNow
            };

            var creado = await _users.CreateAsync(usuario, dto.Password);
            if (!creado.Succeeded)
                return BadRequest(new { errores = creado.Errors.Select(e => e.Description) });

            await _users.AddToRoleAsync(usuario, "Cliente");

            try
            {
                await _usuarios.CreatePerfilAsync(new PerfilCreateDto
                {
                    UsuarioId = usuario.Id,
                    Nombre = usuario.Nombre,
                    Correo = usuario.Email!
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallo al crear el perfil de {Correo}; se compensa la identidad", usuario.Email);
                await _users.DeleteAsync(usuario);
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { mensaje = "No se pudo completar el registro. Intente nuevamente." });
            }

            usuario.Activo = true;
            await _users.UpdateAsync(usuario);

            try
            {
                await _notificaciones.EnviarAsync(new EnvioDto
                {
                    Para = usuario.Email!,
                    Asunto = "Bienvenida a AA01",
                    Plantilla = "ConfirmacionRegistro",
                    Datos = new Dictionary<string, string> { ["nombre"] = usuario.Nombre }
                }, delay);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallo al enviar el correo de bienvenida a {Correo}", usuario.Email);
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                usuarioId = usuario.Id,
                correo = usuario.Email,
                rol = "Cliente",
                mensaje = "Registro exitoso. Revise su correo."
            });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            var usuario = await _users.FindByEmailAsync(dto.Correo);

            if (usuario is null || !usuario.Activo || await _users.IsLockedOutAsync(usuario))
                return Unauthorized(new { mensaje = "Credenciales inválidas." });

            if (!await _users.CheckPasswordAsync(usuario, dto.Password))
            {
                await _users.AccessFailedAsync(usuario);
                return Unauthorized(new { mensaje = "Credenciales inválidas." });
            }

            await _users.ResetAccessFailedCountAsync(usuario);

            var roles = await _users.GetRolesAsync(usuario);
            var token = _jwt.Generate(usuario, roles);

            return Ok(new
            {
                token,
                expiraEn = DateTime.UtcNow.AddMinutes(_jwt.Minutes),
                rol = roles.FirstOrDefault(),
                usuarioId = usuario.Id
            });
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto, [FromQuery] int delay = 0)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            var usuario = await _users.FindByEmailAsync(dto.Correo);

            if (usuario is not null && usuario.Activo)
            {
                var token = await _users.GeneratePasswordResetTokenAsync(usuario);
                var baseUrl = _configuration["Frontend:BaseUrl"] ?? "https://localhost:7151";
                var enlace = $"{baseUrl}/reset-password.html" +
                             $"?token={Uri.EscapeDataString(token)}" +
                             $"&email={Uri.EscapeDataString(usuario.Email!)}";

                try
                {
                    await _notificaciones.EnviarAsync(new EnvioDto
                    {
                        Para = usuario.Email!,
                        Asunto = "Restablece tu contraseña",
                        Plantilla = "RecuperacionPassword",
                        Datos = new Dictionary<string, string>
                        {
                            ["nombre"] = usuario.Nombre,
                            ["enlace"] = enlace
                        }
                    }, delay);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Fallo al enviar la recuperación a {Correo}", usuario.Email);
                }
            }

            return Accepted(new { mensaje = "Si la cuenta existe, se ha enviado un enlace de recuperación." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            var usuario = await _users.FindByEmailAsync(dto.Correo);
            if (usuario is null)
                return BadRequest(new { mensaje = "Solicitud no válida." });

            var resultado = await _users.ResetPasswordAsync(usuario, dto.Token, dto.NuevaPassword);
            if (!resultado.Succeeded)
                return BadRequest(new { mensaje = "El enlace no es válido, venció o ya fue usado." });

            await _users.ResetAccessFailedCountAsync(usuario);
            return NoContent();
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            var usuario = await _users.FindByIdAsync(ObtenerUsuarioId());
            if (usuario is null)
                return Unauthorized(new { mensaje = "No autorizado." });

            var resultado = await _users.ChangePasswordAsync(usuario, dto.PasswordActual, dto.NuevaPassword);
            if (!resultado.Succeeded)
                return BadRequest(new { mensaje = "La contraseña actual es incorrecta o la nueva no cumple los requisitos." });

            return NoContent();
        }

        private string ObtenerUsuarioId()
        {
            return User.FindFirst("sub")?.Value
                   ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("usuarioId")?.Value
                   ?? string.Empty;
        }

        private IEnumerable<string> Errores()
        {
            return ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
        }
    }
}
