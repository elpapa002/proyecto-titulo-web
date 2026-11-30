namespace CompraVenta.Api.DTOs
{
    // categoria con su lista de subcategorias
    public class CategoriaArbolDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Ruta { get; set; }
        public int? PadreId { get; set; }
        public List<CategoriaDto> Subcategorias { get; set; }
    }
}
