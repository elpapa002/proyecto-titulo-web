namespace CompraVenta.Api.DTOs
{
    // cuantas calificaciones hay de cierta cantidad de estrellas (para el reporte)
    public class NotaCantidadDto
    {
        public int Estrellas { get; set; }
        public int Cantidad { get; set; }
        public int Porcentaje { get; set; }
    }
}
