namespace CompraVenta.Api.DTOs
{
    // compañia que devuelve la API
    public class CompaniaDto
    {
        public int Id { get; set; }
        public string Rut { get; set; }
        public string Nombre { get; set; }
        public int Personas { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string SitioWeb { get; set; }
        public string Direccion { get; set; }
    }
}
