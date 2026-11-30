namespace CompraVenta.Api.DTOs
{
    // pregunta que devuelve la API, con su respuesta si la tiene
    public class PreguntaDto
    {
        public int Id { get; set; }
        public int ProductoId { get; set; }
        public int ClienteId { get; set; }
        public string Texto { get; set; }
        public string Fecha { get; set; }
        public string Respuesta { get; set; }
        public string FechaRespuesta { get; set; }
        public string Cliente { get; set; }
        public string NombreProducto { get; set; }
    }
}
