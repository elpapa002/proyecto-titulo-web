using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // ofertas de las publicaciones (precio rebajado entre dos fechas, maximo 90 dias)
    [ApiController]
    [Route("api/ofertas")]
    public class OfertasController : ControllerBase
    {
        private const int DiasMaximos = 90;

        private readonly AppDbContext _context;
        public OfertasController(AppDbContext context) => _context = context;

        // GET /api/vendedores/{vendedorId}/ofertas
        // lista las ofertas de un emprendedor
        // ruta: vendedorId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/vendedores/{vendedorId}/ofertas")]
        public async Task<IActionResult> GetOfertasVendedor(int vendedorId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(vendedorId) is null)
                    return NotFound(RespuestaApi.Error("Vendedor no encontrado."));

                var ofertas = await _context.Ofertas
                    .Include(o => o.Producto)
                    .Where(o => o.VendedorId == vendedorId)
                    .OrderBy(o => o.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Ofertas obtenidas.", ofertas.Select(Mapeo.DeOferta).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetOfertasVendedor: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las ofertas."));
            }
        }

        // POST /api/ofertas
        // crea una oferta; si difundir viene en true se les avisa a todos los clientes
        // body: OfertaCrearDto (vendedorId, productoId, precioOferta, inicio, fin, difundir)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearOferta(OfertaCrearDto datos)
        {
            try
            {
                if (!this.Puede(datos.VendedorId)) return this.SinPermiso("Solo puedes crear ofertas a tu nombre.");
                var vendedor = await _context.Usuarios.FindAsync(datos.VendedorId);
                if (vendedor is null) return NotFound(RespuestaApi.Error("El vendedor no existe."));
                if (!vendedor.EsVendedor) return Conflict(RespuestaApi.Error("El usuario no tiene el rol Vendedor."));

                var inicioValido = Validaciones.LeerFecha(datos.Inicio, out var inicio);
                var finValido = Validaciones.LeerFecha(datos.Fin, out var fin);
                var fechasPasadas = new List<string>();
                if (inicioValido && inicio < Validaciones.Hoy()) fechasPasadas.Add("La oferta no puede comenzar en una fecha pasada.");
                if (finValido && fin < Validaciones.Hoy()) fechasPasadas.Add("La oferta no puede terminar en una fecha pasada.");
                if (fechasPasadas.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", fechasPasadas));

                var problema = await ValidarOferta(datos, 0, datos.VendedorId, true);
                if (problema != null) return problema;

                var producto = await _context.Productos.FindAsync(datos.ProductoId);
                var oferta = new Oferta
                {
                    VendedorId = datos.VendedorId,
                    ProductoId = datos.ProductoId,
                    Producto = producto,
                    PrecioOferta = datos.PrecioOferta,
                    Inicio = inicio,
                    Fin = fin,
                    Difundir = datos.Difundir ?? false
                };
                _context.Ofertas.Add(oferta);

                if (oferta.Difundir)
                {
                    var clientes = await _context.Usuarios.Where(u => u.EsCliente && u.Id != datos.VendedorId).ToListAsync();
                    foreach (var cliente in clientes)
                    {
                        _context.Notificaciones.Add(new Notificacion
                        {
                            UsuarioId = cliente.Id,
                            Texto = $"Nueva oferta: {producto.Nombre} a {Validaciones.Precio(oferta.PrecioOferta)}.",
                            Fecha = Validaciones.Hoy(),
                            Leida = false,
                            Ruta = $"/tienda/producto/{producto.Id}"
                        });
                    }
                }

                await _context.SaveChangesAsync();
                return Created($"/api/ofertas/{oferta.Id}", RespuestaApi.Exito("Oferta creada.", Mapeo.DeOferta(oferta)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearOferta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear la oferta."));
            }
        }

        // PUT /api/ofertas/{id}
        // cambia una oferta (solo su dueño o el admin)
        // ruta: id
        // body: OfertaCrearDto (vendedorId, productoId, precioOferta, inicio, fin, difundir)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarOferta(int id, OfertaCrearDto datos)
        {
            try
            {
                var oferta = await _context.Ofertas.FindAsync(id);
                if (oferta is null) return NotFound(RespuestaApi.Error("Oferta no encontrada."));
                if (!this.Puede(oferta.VendedorId)) return this.SinPermiso("Solo puedes cambiar tus propias ofertas.");

                Validaciones.LeerFecha(datos.Inicio, out var inicio);
                Validaciones.LeerFecha(datos.Fin, out var fin);
                var cambiaronFechas = inicio != oferta.Inicio || fin != oferta.Fin;

                // si se mueven las fechas, la nueva no puede quedar en el pasado
                if (inicio != oferta.Inicio && inicio != default && inicio < Validaciones.Hoy())
                    return BadRequest(RespuestaApi.Error("Datos inválidos.", new List<string> { "La oferta no puede comenzar en una fecha pasada." }));
                if (fin != oferta.Fin && fin != default && fin < Validaciones.Hoy())
                    return BadRequest(RespuestaApi.Error("Datos inválidos.", new List<string> { "La oferta no puede terminar en una fecha pasada." }));

                var problema = await ValidarOferta(datos, id, oferta.VendedorId, cambiaronFechas);
                if (problema != null) return problema;

                oferta.ProductoId = datos.ProductoId;
                oferta.Producto = await _context.Productos.FindAsync(datos.ProductoId);
                oferta.PrecioOferta = datos.PrecioOferta;
                oferta.Inicio = inicio;
                oferta.Fin = fin;
                if (datos.Difundir != null) oferta.Difundir = datos.Difundir.Value;
                await _context.SaveChangesAsync();

                return Ok(RespuestaApi.Exito("Oferta actualizada.", Mapeo.DeOferta(oferta)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ActualizarOferta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar la oferta."));
            }
        }

        // DELETE /api/ofertas/{id}
        // borra una oferta (solo su dueño o el admin)
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarOferta(int id)
        {
            try
            {
                var oferta = await _context.Ofertas.FindAsync(id);
                if (oferta is null) return NotFound(RespuestaApi.Error("Oferta no encontrada."));
                if (!this.Puede(oferta.VendedorId)) return this.SinPermiso("Solo puedes eliminar tus propias ofertas.");

                _context.Ofertas.Remove(oferta);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Oferta eliminada correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarOferta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la oferta."));
            }
        }

        // revisa las fechas, la duracion, que el precio sea menor y que no choque con otra oferta del mismo
        // producto
        private async Task<IActionResult> ValidarOferta(OfertaCrearDto datos, int idActual, int vendedorId, bool revisarDuracion)
        {
            var errores = new List<string>();
            var inicioValido = Validaciones.LeerFecha(datos.Inicio, out var inicio);
            var finValido = Validaciones.LeerFecha(datos.Fin, out var fin);
            if (!inicioValido) errores.Add("La fecha de inicio debe tener el formato AAAA-MM-DD.");
            if (!finValido) errores.Add("La fecha de término debe tener el formato AAAA-MM-DD.");
            if (inicioValido && finValido && fin < inicio) errores.Add("La fecha de término no puede ser anterior a la de inicio.");
            else if (inicioValido && finValido && revisarDuracion && fin.DayNumber - inicio.DayNumber + 1 > DiasMaximos)
                errores.Add($"La oferta puede durar como máximo {DiasMaximos} días.");

            var producto = await _context.Productos.FindAsync(datos.ProductoId);
            if (producto != null && datos.PrecioOferta >= producto.Precio)
                errores.Add("El precio de oferta debe ser menor al precio normal.");
            else if (producto != null && Math.Round((1 - (double)datos.PrecioOferta / producto.Precio) * 100, MidpointRounding.AwayFromZero) < 1)
                errores.Add("El descuento debe ser de al menos 1%.");

            if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));
            if (producto is null) return NotFound(RespuestaApi.Error("El producto no existe."));
            if (producto.VendedorId != vendedorId) return Conflict(RespuestaApi.Error("El producto no pertenece a este vendedor."));

            var cruzada = await _context.Ofertas.AnyAsync(o =>
                o.Id != idActual && o.ProductoId == datos.ProductoId && o.Inicio <= fin && o.Fin >= inicio);
            if (cruzada) return Conflict(RespuestaApi.Error("Ese producto ya tiene una oferta en esas fechas."));

            return null;
        }
    }
}
