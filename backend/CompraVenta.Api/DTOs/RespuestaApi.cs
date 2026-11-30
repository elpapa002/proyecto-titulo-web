namespace CompraVenta.Api.DTOs
{
    // formato de todas las respuestas de la API: success, message, data y errors
    public class RespuestaApi
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public object Data { get; set; }
        public List<string> Errors { get; set; }

        // respuesta cuando todo salio bien (success = true) con los datos
        public static RespuestaApi Exito(string mensaje, object datos)
        {
            return new RespuestaApi { Success = true, Message = mensaje, Data = datos, Errors = null };
        }

        // respuesta de error (success = false) con el mensaje y la lista de errores
        public static RespuestaApi Error(string mensaje, List<string> errores = null)
        {
            return new RespuestaApi { Success = false, Message = mensaje, Data = null, Errors = errores };
        }
    }
}
