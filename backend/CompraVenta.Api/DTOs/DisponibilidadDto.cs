namespace CompraVenta.Api.DTOs
{
    // RUN, correos y RUT de empresa que se revisan en el registro
    public class DisponibilidadDto
    {
        public string Run { get; set; }
        public List<string> Correos { get; set; }
        public string RutEmpresa { get; set; }
    }
}
