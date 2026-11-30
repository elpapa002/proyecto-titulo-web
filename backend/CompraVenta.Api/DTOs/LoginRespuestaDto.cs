namespace CompraVenta.Api.DTOs
{
    // respuesta del login: datos del usuario y el token
    public class LoginRespuestaDto
    {
        public UsuarioDto Usuario { get; set; }
        public string Token { get; set; }
    }
}
