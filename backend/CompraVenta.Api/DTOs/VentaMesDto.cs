namespace CompraVenta.Api.DTOs
{
    // pedidos y total vendido en un mes (para el grafico del reporte)
    public class VentaMesDto
    {
        public string Mes { get; set; }
        public string Etiqueta { get; set; }
        public int Pedidos { get; set; }
        public int Total { get; set; }
    }
}
