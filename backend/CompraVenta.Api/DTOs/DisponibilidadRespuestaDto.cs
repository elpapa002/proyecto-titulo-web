namespace CompraVenta.Api.DTOs
{
    // resultado de la revision del registro: que datos ya estan ocupados
    public class DisponibilidadRespuestaDto
    {
        public bool RunOcupado { get; set; }
        public List<string> CorreosOcupados { get; set; } = new List<string>();
        public bool RutEmpresaOcupado { get; set; }
    }
}
