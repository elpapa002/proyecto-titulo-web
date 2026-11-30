using System.ComponentModel.DataAnnotations;

namespace CompraVenta.Api.DTOs
{
    // un producto y su cantidad dentro de una cotizacion
    public class ItemCotizacionDto
    {
        public int? ProductoId { get; set; }

        public string Nombre { get; set; }

        // talla o color elegido (opcional, solo al pedir la cotizacion)
        public int? VarianteId { get; set; }

        [Range(1, 9999, ErrorMessage = "La cantidad de cada producto debe estar entre 1 y 9999.")]
        public int Cantidad { get; set; }
    }
}
