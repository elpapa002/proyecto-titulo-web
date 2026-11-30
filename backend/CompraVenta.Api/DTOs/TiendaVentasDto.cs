namespace CompraVenta.Api.DTOs
{
    // tienda en el ranking de las que mas venden (reporte de la plataforma)
    public class TiendaVentasDto
    {
        public int Lugar { get; set; }
        public int VendedorId { get; set; }
        public string Tienda { get; set; }
        public int Pedidos { get; set; }
        public int Total { get; set; }
    }
}
