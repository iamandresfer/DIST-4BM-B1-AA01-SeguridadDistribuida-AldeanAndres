using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;
using Usuarios.Api.Services;

namespace Usuarios.Api.Controllers
{
    [Route("api/perfiles")]
    [ApiController]
    public class PerfilesController : ControllerBase
    {
        private readonly UsuariosDBContext _context;
        private readonly NotificacionesClient _notificaciones;
        private readonly ILogger<PerfilesController> _logger;

        public PerfilesController(
            UsuariosDBContext context,
            NotificacionesClient notificaciones,
            ILogger<PerfilesController> logger)
        {
            _context = context;
            _notificaciones = notificaciones;
            _logger = logger;
        }

        [HttpPost("interno")]
        public async Task<IActionResult> Crear([FromBody] PerfilCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            if (await _context.Perfiles.AnyAsync(p => p.UsuarioId == dto.UsuarioId))
                return Ok(new { mensaje = "El perfil ya existe." });

            var perfil = new Perfil
            {
                UsuarioId = dto.UsuarioId,
                Nombre = dto.Nombre,
                Correo = dto.Correo,
                FechaCreacion = DateTime.UtcNow
            };

            _context.Perfiles.Add(perfil);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo crear el perfil." });
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                perfil.UsuarioId,
                perfil.Nombre,
                perfil.Correo,
                perfil.FechaCreacion
            });
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> MiPerfil()
        {
            if (!Guid.TryParse(ObtenerUsuarioId(), out var usuarioId))
                return Unauthorized(new { mensaje = "No autorizado." });

            var perfil = await _context.Perfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            return perfil is null
                ? NotFound(new { mensaje = "Perfil no encontrado." })
                : Ok(perfil);
        }

        [HttpPut("me")]
        [Authorize]
        public async Task<IActionResult> Actualizar([FromBody] PerfilUpdateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            if (!Guid.TryParse(ObtenerUsuarioId(), out var usuarioId))
                return Unauthorized(new { mensaje = "No autorizado." });

            var perfil = await _context.Perfiles.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);
            if (perfil is null)
                return NotFound(new { mensaje = "Perfil no encontrado." });

            perfil.Nombre = dto.Nombre;
            perfil.Telefono = dto.Telefono;
            perfil.Ciudad = dto.Ciudad;
            perfil.FechaModificacion = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { mensaje = "No se pudo actualizar el perfil." });
            }

            try
            {
                await _notificaciones.AvisarCambioAsync(perfil.Correo, perfil.Nombre);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo enviar el aviso de modificación de perfil");
            }

            return NoContent();
        }

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Listar()
        {
            var perfiles = await _context.Perfiles
                .AsNoTracking()
                .OrderBy(p => p.FechaCreacion)
                .ToListAsync();

            return Ok(perfiles);
        }

        [HttpGet("{usuarioId:guid}")]
        [Authorize]
        public async Task<IActionResult> Obtener(Guid usuarioId)
        {
            if (usuarioId != ObtenerIdSeguro() && !User.IsInRole("Administrador"))
                return Forbid();

            var perfil = await _context.Perfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            return perfil is null
                ? NotFound(new { mensaje = "Perfil no encontrado." })
                : Ok(perfil);
        }

        private string ObtenerUsuarioId()
        {
            return User.FindFirst("sub")?.Value
                   ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("usuarioId")?.Value
                   ?? string.Empty;
        }

        private Guid ObtenerIdSeguro()
        {
            return Guid.TryParse(ObtenerUsuarioId(), out var id) ? id : Guid.Empty;
        }

        private IEnumerable<string> Errores()
        {
            return ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
        }
    }
}
