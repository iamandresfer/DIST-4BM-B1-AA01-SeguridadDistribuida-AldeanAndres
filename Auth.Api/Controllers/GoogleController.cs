using System.Net;
using System.Security.Claims;
using Auth.Api.DTOs;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class GoogleController : ControllerBase
    {
        private const string EsquemaExterno = "GoogleExternal";
        private const string Proveedor = "Google";

        private readonly UserManager<AppUser> _users;
        private readonly JwtTokenService _jwt;
        private readonly UsuariosClient _usuarios;
        private readonly ILogger<GoogleController> _logger;

        public GoogleController(
            UserManager<AppUser> users,
            JwtTokenService jwt,
            UsuariosClient usuarios,
            ILogger<GoogleController> logger)
        {
            _users = users;
            _jwt = jwt;
            _usuarios = usuarios;
            _logger = logger;
        }

        [HttpGet("google-login")]
        public IActionResult Iniciar()
        {
            return Challenge(
                new AuthenticationProperties { RedirectUri = "/api/auth/google-callback" },
                GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("google-callback")]
        public async Task<IActionResult> Callback()
        {
            var autenticacion = await HttpContext.AuthenticateAsync(EsquemaExterno);

            if (!autenticacion.Succeeded || autenticacion.Principal is null)
                return Unauthorized(Pagina("Google no autorizado", "No se pudo validar la respuesta de Google."));

            var principal = autenticacion.Principal;
            var sub = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? principal.FindFirst("sub")?.Value;
            var correo = principal.FindFirst(ClaimTypes.Email)?.Value
                         ?? principal.FindFirst("email")?.Value;
            var nombre = principal.FindFirst(ClaimTypes.Name)?.Value
                         ?? principal.FindFirst("name")?.Value
                         ?? correo;
            var verificado = principal.FindFirst("email_verified")?.Value;

            await HttpContext.SignOutAsync(EsquemaExterno);

            if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(correo))
                return Unauthorized(Pagina("Google no autorizado", "La identidad externa no tiene identificador o correo."));

            if (verificado is not null && !verificado.Equals("true", StringComparison.OrdinalIgnoreCase))
                return Unauthorized(Pagina("Google no autorizado", "El correo de Google no está verificado."));

            var usuario = await _users.FindByLoginAsync(Proveedor, sub);
            var esNuevo = false;

            if (usuario is null)
            {
                var correoCuenta = correo;

                // Si ya existe una identidad local con ese correo, NO se vincula automáticamente.
                // Se crea una cuenta Cliente distinta usando un alias del correo para respetar RequireUniqueEmail.
                if (await _users.FindByEmailAsync(correo) is not null)
                    correoCuenta = ConstruirAlias(correo, sub);

                usuario = new AppUser
                {
                    UserName = correoCuenta,
                    Email = correoCuenta,
                    Nombre = nombre ?? correo,
                    EmailConfirmed = true,
                    Activo = true,
                    FechaCreacion = DateTime.UtcNow
                };

                var creado = await _users.CreateAsync(usuario);
                if (!creado.Succeeded)
                    return StatusCode(500, Pagina("Error", "No se pudo crear la cuenta de Google."));

                await _users.AddToRoleAsync(usuario, "Cliente");
                await _users.AddLoginAsync(usuario, new UserLoginInfo(Proveedor, sub, "Google"));
                esNuevo = true;
            }

            if (!usuario.Activo)
                return Unauthorized(Pagina("Cuenta desactivada", "Su cuenta está desactivada."));

            if (esNuevo)
            {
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
                    _logger.LogWarning(ex, "Fallo al crear el perfil de la cuenta Google {Correo}; se compensa", usuario.Email);
                    await _users.DeleteAsync(usuario);
                    return StatusCode(502, Pagina(
                        "No se pudo completar el ingreso",
                        "No se pudo crear el perfil. Intente nuevamente."));
                }
            }

            var roles = await _users.GetRolesAsync(usuario);
            var token = _jwt.Generate(usuario, roles);

            return Content(Pagina(
                "Ingreso con Google correcto",
                $"<p>Usuario: {WebUtility.HtmlEncode(usuario.Email)}</p>" +
                $"<p>Rol local: {WebUtility.HtmlEncode(roles.FirstOrDefault() ?? "Cliente")}</p>" +
                "<p>Token JWT emitido por Auth.Api:</p>" +
                $"<textarea rows=\"6\" style=\"width:100%\">{WebUtility.HtmlEncode(token)}</textarea>"),
                "text/html");
        }

        private static string ConstruirAlias(string correo, string sub)
        {
            var partes = correo.Split('@');
            var domino = partes.Length > 1 ? partes[1] : "localhost";
            var local = partes[0];
            if (local.Length > 60)
                local = local[..60];

            var sufijo = new string(sub.Where(char.IsLetterOrDigit).Take(10).ToArray());
            if (sufijo.Length == 0)
                sufijo = Guid.NewGuid().ToString("N")[..10];

            return $"{local}+google{sufijo}@{domino}";
        }

        private static string Pagina(string titulo, string contenido)
        {
            return $@"<!doctype html><html lang=""es""><head><meta charset=""utf-8"">
<title>{WebUtility.HtmlEncode(titulo)}</title>
<style>body{{font-family:Segoe UI,Arial,sans-serif;max-width:760px;margin:40px auto;padding:0 20px}}</style>
</head><body><h1>{WebUtility.HtmlEncode(titulo)}</h1>{contenido}</body></html>";
        }
    }
}
