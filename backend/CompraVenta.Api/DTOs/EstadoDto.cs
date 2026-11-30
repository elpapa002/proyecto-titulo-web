using System.ComponentModel.DataAnnotations;

namespace CompraVenta.Api.DTOs
{
    // estado nuevo de una cotizacion (Aceptada o Rechazada)
    public class EstadoDto
    {
        [Required(ErrorMessage = "El estado es obligatorio.")]
        public string Estado { get; set; }
    }
}
