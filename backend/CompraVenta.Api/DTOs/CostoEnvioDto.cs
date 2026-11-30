namespace CompraVenta.Api.DTOs
{
    // costo de despacho a una comuna que devuelve la API
    public class CostoEnvioDto
    {
        public int Id { get; set; }
        public int VendedorId { get; set; }
        public string Comuna { get; set; }
        public int Costo { get; set; }
        public int Dias { get; set; }
    }
}
