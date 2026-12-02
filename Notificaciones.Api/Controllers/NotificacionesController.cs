using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Models;
using Notificaciones.Api.Services;

namespace Notificaciones.Api.Controllers
{
    [ApiController]
    [Route("api/notificaciones")]
    public class NotificacionesController : ControllerBase
    {
        private readonly NotificacionesDBContext _context;
        private readonly EmailSender _email;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<NotificacionesController> _logger;

        public NotificacionesController(
            NotificacionesDBContext context,
            EmailSender email,
            IWebHostEnvironment environment,
            ILogger<NotificacionesController> logger)
        {
            _context = context;
            _email = email;
            _environment = environment;
            _logger = logger;
        }

        [HttpPost("envios")]
        public async Task<IActionResult> Enviar([FromBody] EnvioDto dto, [FromQuery] int delay = 0)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errores = Errores() });

            if (_environment.IsDevelopment() && delay > 0)
                await Task.Delay(Math.Clamp(delay, 0, 60000));

            var envio = new EnvioCorreo
            {
                Id = Guid.NewGuid(),
                Para = dto.Para,
                Asunto = dto.Asunto,
                Plantilla = dto.Plantilla,
                Estado = "Pendiente",
                FechaCreacion = DateTime.UtcNow
            };

            _context.EnviosCorreo.Add(envio);
            await _context.SaveChangesAsync();

            try
            {
                await _email.EnviarAsync(dto);
                envio.Estado = "Enviado";
            }
            catch (Exception ex)
            {
                envio.Estado = "Fallido";
                envio.Error = ex.GetType().Name;
                _logger.LogWarning("Fallo en el envío SMTP: {Tipo}", ex.GetType().Name);
            }

            envio.FechaEnvio = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            if (envio.Estado == "Fallido")
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { mensaje = "No se pudo enviar el correo." });

            return Accepted(new { envioId = envio.Id, estado = envio.Estado });
        }

        [HttpGet("envios")]
        public async Task<IActionResult> Listar()
        {
            var envios = await _context.EnviosCorreo
                .AsNoTracking()
                .OrderByDescending(e => e.FechaCreacion)
                .Select(e => new
                {
                    e.Id,
                    e.Para,
                    e.Asunto,
                    e.Plantilla,
                    e.Estado,
                    e.FechaCreacion,
                    e.FechaEnvio,
                    e.Error
                })
                .ToListAsync();

            return Ok(envios);
        }

        private IEnumerable<string> Errores()
        {
            return ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
        }
    }
}
