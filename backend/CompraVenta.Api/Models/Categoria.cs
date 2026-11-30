using System.ComponentModel.DataAnnotations.Schema;

namespace CompraVenta.Api.Models
{
    // tabla categoria: categorias y subcategorias (padre_id apunta a la categoria de arriba)
    [Table("categoria")]
    public class Categoria
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("nombre")]
        public string Nombre { get; set; }

        [Column("ruta")]
        public string Ruta { get; set; }

        [Column("padre_id")]
        public int? PadreId { get; set; }
    }
}
