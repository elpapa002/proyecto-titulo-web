using System.ComponentModel.DataAnnotations;

namespace CompraVenta.Api.DTOs
{
    // precio que pone el emprendedor a un producto de la cotizacion
    public class PrecioCotizacionDto
    {
        public int? ProductoId { get; set; }

        [Range(1, 100000000, ErrorMessage = "Cada precio debe ser mayor a 0.")]
        public int Precio { get; set; }
    }
}
