namespace CompraVenta.Api.DTOs
{
    // mensaje del chat que devuelve la API
    public class MensajeDto
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public int VendedorId { get; set; }
        public int AutorId { get; set; }
        public string Texto { get; set; }
        public string Fecha { get; set; }
    }
}
