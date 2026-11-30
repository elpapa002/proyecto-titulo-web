namespace CompraVenta.Api.DTOs
{
    // telefono que devuelve la API
    public class TelefonoDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Numero { get; set; }
    }
}
