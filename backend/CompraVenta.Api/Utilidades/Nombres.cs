using CompraVenta.Api.Models;

namespace CompraVenta.Api.Utilidades
{
    // arma los nombres que se muestran (nombre corto de la persona y nombre de la tienda)
    public static class Nombres
    {
        // primera palabra de un texto (para sacar el primer nombre o apellido)
        private static string PrimeraPalabra(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            return texto.Trim().Split(' ')[0];
        }

        // primer nombre de la persona
        public static string Primero(Usuario usuario)
        {
            if (usuario == null) return "Cliente";
            return PrimeraPalabra(usuario.Nombres);
        }

        // primer nombre y primer apellido (ej: Camila Rojas)
        public static string Corto(Usuario usuario)
        {
            if (usuario == null) return "Cliente";
            return (PrimeraPalabra(usuario.Nombres) + " " + PrimeraPalabra(usuario.Apellidos)).Trim();
        }

        // nombre de la tienda: el de su compania o, si no tiene, el nombre corto del emprendedor
        public static string Tienda(Usuario vendedor)
        {
            if (vendedor == null) return "Emprendedor";
            if (vendedor.Compania != null) return vendedor.Compania.Nombre;
            return Corto(vendedor);
        }
    }
}
