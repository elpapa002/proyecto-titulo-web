namespace CompraVenta.Api.DTOs
{
    // correo adicional que devuelve la API
    public class CorreoDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Correo { get; set; }
    }
}
