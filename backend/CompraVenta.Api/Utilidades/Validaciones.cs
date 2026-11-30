using System.Globalization;
using System.Text.RegularExpressions;

namespace CompraVenta.Api.Utilidades
{
    // validaciones y formatos que usan varios controladores (correo, fechas y precios)
    public static class Validaciones
    {
        public const string FormatoCorreo = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";

        // revisa que el correo tenga la forma algo@algo.algo
        public static bool EsCorreo(string correo)
        {
            return !string.IsNullOrWhiteSpace(correo) && Regex.IsMatch(correo.Trim(), FormatoCorreo);
        }

        // deja solo los numeros del texto (se usa para comparar telefonos)
        public static string SoloDigitos(string texto)
        {
            if (texto == null) return "";
            return new string(texto.Where(char.IsDigit).ToArray());
        }

        // lee una fecha con formato AAAA-MM-DD
        public static bool LeerFecha(string texto, out DateOnly fecha)
        {
            return DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);
        }

        // fecha de hoy
        public static DateOnly Hoy()
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }

        // fecha en texto AAAA-MM-DD
        public static string Texto(DateOnly fecha)
        {
            return fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // lo mismo, pero si la fecha viene vacia devuelve un texto vacio
        public static string Texto(DateOnly? fecha)
        {
            if (fecha == null) return "";
            return Texto(fecha.Value);
        }

        // precio con formato chileno (ej: $19.990)
        public static string Precio(int valor)
        {
            return "$" + valor.ToString("N0", CultureInfo.InvariantCulture).Replace(",", ".");
        }
    }
}
