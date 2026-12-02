namespace Auth.Api.DTOs
{
    public class PerfilCreateDto
    {
        public Guid UsuarioId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
    }

    public class EnvioDto
    {
        public string Para { get; set; } = string.Empty;
        public string Asunto { get; set; } = string.Empty;
        public string Plantilla { get; set; } = string.Empty;
        public Dictionary<string, string> Datos { get; set; } = new();
    }
}
