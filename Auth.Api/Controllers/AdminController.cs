using Auth.Api.Data;
using Auth.Api.DTOs;
using Auth.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers
{
    [ApiController]
    [Route("api/auth/usuarios")]
    [Authorize(Roles = "Administrador")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<AppUser> _users;
        private readonly AuthDbContext _context;

        public AdminController(UserManager<AppUser> users, AuthDbContext context)
        {
            _users = users;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var usuarios = await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.FechaCreacion)
                .Select(u => new
                {
                    u.Id,
                    u.Nombre,
                    u.Email,
                    u.Activo,
                    u.FechaCreacion
                })
                .ToListAsync();

            var resultado = new List<object>();
            foreach (var usuario in usuarios)
            {
                var roles = await _users.GetRolesAsync(
                    await _users.FindByIdAsync(usuario.Id.ToString()) ?? new AppUser());
                resultado.Add(new { usuario.Id, usuario.Nombre, usuario.Email, usuario.Activo, Roles = roles });
            }

            return Ok(resultado);
        }

        [HttpPatch("{usuarioId:guid}/roles")]
        public async Task<IActionResult> CambiarRol(Guid usuarioId, [FromBody] CambiarRolDto dto)
        {
            if (dto.Rol != "Cliente" && dto.Rol != "Administrador")
                return BadRequest(new { mensaje = "Rol no válido. Use Cliente o Administrador." });

            var usuario = await _users.FindByIdAsync(usuarioId.ToString());
            if (usuario is null)
                return NotFound(new { mensaje = "Usuario no encontrado." });

            var actuales = await _users.GetRolesAsync(usuario);

            if (actuales.Contains("Administrador") && dto.Rol != "Administrador" && EsUltimoAdministrador(usuarioId))
                return BadRequest(new { mensaje = "No se puede quitar el rol al último administrador activo." });

            foreach (var rol in actuales.ToList())
                await _users.RemoveFromRoleAsync(usuario, rol);

            await _users.AddToRoleAsync(usuario, dto.Rol);
            return NoContent();
        }

        [HttpPatch("{usuarioId:guid}/estado")]
        public async Task<IActionResult> CambiarEstado(Guid usuarioId, [FromBody] CambiarEstadoDto dto)
        {
            var usuario = await _users.FindByIdAsync(usuarioId.ToString());
            if (usuario is null)
                return NotFound(new { mensaje = "Usuario no encontrado." });

            if (!dto.Activo && usuario.Activo &&
                (await _users.IsInRoleAsync(usuario, "Administrador")) && EsUltimoAdministrador(usuarioId))
                return BadRequest(new { mensaje = "No se puede desactivar al último administrador activo." });

            usuario.Activo = dto.Activo;
            await _users.UpdateAsync(usuario);
            return NoContent();
        }

        private bool EsUltimoAdministrador(Guid usuarioId)
        {
            var administradores = _context.Users
                .Where(u => u.Activo)
                .Join(_context.UserRoles, u => u.Id, ur => ur.UserId, (u, ur) => new { u, ur })
                .Join(_context.Roles, x => x.ur.RoleId, r => r.Id, (x, r) => new { x.u, r })
                .Count(x => x.r.Name == "Administrador");

            var esAdministrador = _context.UserRoles
                .Any(ur => ur.UserId == usuarioId &&
                           _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrador"));

            return esAdministrador && administradores <= 1;
        }
    }
}
