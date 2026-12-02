using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Notificaciones.Api.Services
{
    public class EmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task EnviarAsync(DTOs.EnvioDto envio)
        {
            var mensaje = new MimeMessage();
            var user = _configuration["Smtp:User"] ?? string.Empty;
            var from = _configuration["Smtp:From"] ?? user;

            mensaje.From.Add(new MailboxAddress(_configuration["Smtp:FromName"] ?? "AA01", from));
            mensaje.To.Add(MailboxAddress.Parse(envio.Para));
            mensaje.Subject = envio.Asunto;
            mensaje.Body = new BodyBuilder { HtmlBody = Render(envio) }.ToMessageBody();

            using var cliente = new SmtpClient();
            await cliente.ConnectAsync(
                _configuration["Smtp:Host"] ?? "smtp.gmail.com",
                _configuration.GetValue<int>("Smtp:Port", 587),
                SecureSocketOptions.StartTls);
            await cliente.AuthenticateAsync(user, _configuration["Smtp:Password"] ?? string.Empty);
            await cliente.SendAsync(new SendRequest(mensaje));
            await cliente.DisconnectAsync(true);
        }

        private static string Render(DTOs.EnvioDto envio)
        {
            var nombre = Obtener(envio, "nombre");
            var enlace = Obtener(envio, "enlace");

            return envio.Plantilla switch
            {
                "RecuperacionPassword" => $@"
                    <h2>Restablecimiento de contraseña</h2>
                    <p>Hola {nombre}:</p>
                    <p>Recibimos una solicitud para cambiar tu contraseña. Usa el siguiente enlace:</p>
                    <p><a href=""{enlace}"">Restablecer contraseña</a></p>
                    <p>El enlace vence pronto y solo puede usarse una vez. Si no fuiste tú, ignora este correo.</p>",
                "PerfilActualizado" => $@"
                    <h2>Perfil actualizado</h2>
                    <p>Hola {nombre}: tus datos personales fueron modificados correctamente.</p>",
                _ => $@"
                    <h2>Bienvenido a AA01</h2>
                    <p>Hola {nombre}: tu cuenta de Cliente fue creada correctamente.</p>"
            };
        }

        private static string Obtener(DTOs.EnvioDto envio, string clave)
        {
            return envio.Datos.TryGetValue(clave, out var valor) ? valor : string.Empty;
        }
    }
}
