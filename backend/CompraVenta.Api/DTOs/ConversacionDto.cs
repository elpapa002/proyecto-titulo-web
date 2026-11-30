namespace CompraVenta.Api.DTOs
{
    // resumen de una conversacion: con quien es, el ultimo mensaje y su fecha
    public class ConversacionDto
    {
        public int ClienteId { get; set; }
        public int VendedorId { get; set; }
        public string Nombre { get; set; }
        public string Ultimo { get; set; }
        public string Fecha { get; set; }
    }
}
