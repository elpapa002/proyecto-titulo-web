using System.ComponentModel.DataAnnotations;
using CompraVenta.Api.Utilidades;

namespace CompraVenta.Api.DTOs
{
    // clave actual y clave nueva para cambiar la clave
    public class CambioClaveDto
    {
        public string Run { get; set; }

        [Required(ErrorMessage = "La clave actual es obligatoria.")]
        [RegularExpression(Claves.FormatoCifrado, ErrorMessage = Claves.MensajeSinCifrar)]
        public string ClaveActual { get; set; }

        [Required(ErrorMessage = "La clave nueva es obligatoria.")]
        [RegularExpression(Claves.FormatoCifrado, ErrorMessage = Claves.MensajeSinCifrar)]
        public string ClaveNueva { get; set; }
    }
}
