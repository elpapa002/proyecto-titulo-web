using System.ComponentModel.DataAnnotations;

namespace CompraVenta.Api.DTOs
{
    // foto en base64 y su tipo (image/jpeg, image/png o image/webp)
    public class FotoCrearDto
    {
        [Required(ErrorMessage = "El tipo de la foto es obligatorio.")]
        public string Tipo { get; set; }

        // la imagen en base64 (sin el "data:image/...;base64,")
        [Required(ErrorMessage = "La foto es obligatoria.")]
        public string Datos { get; set; }
    }
}
