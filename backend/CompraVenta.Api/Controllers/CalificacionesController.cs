using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // calificaciones (reseñas) que deja el cliente despues de recibir una compra
    [ApiController]
    [Route("api/calificaciones")]
    public class CalificacionesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public CalificacionesController(AppDbContext context) => _context = context;

        // GET /api/productos/{productoId}/calificaciones
        // lista las reseñas de una publicacion
        // ruta: productoId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/productos/{productoId}/calificaciones")]
        public async Task<IActionResult> GetCalificacionesProducto(int productoId)
        {
            try
            {
                if (await _context.Productos.FindAsync(productoId) is null)
                    return NotFound(RespuestaApi.Error("No existe la publicación."));

                var calificaciones = await _context.Calificaciones
                    .Include(c => c.Cliente)
                    .Where(c => c.ProductoId == productoId)
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Calificaciones obtenidas.", calificaciones.Select(Mapeo.DeCalificacion).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCalificacionesProducto: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las calificaciones."));
            }
        }

        // POST /api/calificaciones
        // el cliente califica el producto y al vendedor de una compra entregada y se recalcula el promedio
        // del producto
        // body: CalificacionCrearDto (ventaId, productoId, vendedorId, clienteId, notaProducto, notaVendedor,
        // comentario)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearCalificacion(CalificacionCrearDto datos)
        {
            try
            {
                var venta = await _context.Ventas.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.Id == datos.VentaId);
                if (venta is null) return NotFound(RespuestaApi.Error("La compra no existe."));

                if (!this.Puede(datos.ClienteId)) return this.SinPermiso("Solo puedes calificar tus propias compras.");
                var cliente = await _context.Usuarios.FindAsync(datos.ClienteId);
                if (cliente is null) return NotFound(RespuestaApi.Error("El cliente no existe."));

                if (venta.ClienteId != datos.ClienteId) return Conflict(RespuestaApi.Error("Esta compra no pertenece al cliente."));
                if (venta.EstadoPedido != "Entregado") return Conflict(RespuestaApi.Error("Solo puedes calificar compras entregadas."));
                if (venta.Calificada) return Conflict(RespuestaApi.Error("Esta compra ya fue calificada."));
                if (!venta.Detalles.Any(d => d.ProductoId == datos.ProductoId))
                    return Conflict(RespuestaApi.Error("Ese producto no está en la compra."));

                var producto = await _context.Productos.FindAsync(datos.ProductoId);
                if (producto is null) return NotFound(RespuestaApi.Error("El producto no existe."));

                var calificacion = new Calificacion
                {
                    VentaId = venta.Id,
                    ProductoId = producto.Id,
                    VendedorId = venta.VendedorId,
                    ClienteId = cliente.Id,
                    Cliente = cliente,
                    NotaProducto = datos.NotaProducto,
                    NotaVendedor = datos.NotaVendedor,
                    Comentario = (datos.Comentario ?? "").Trim(),
                    Fecha = Validaciones.Hoy()
                };
                _context.Calificaciones.Add(calificacion);

                var resenas = producto.Resenas + 1;
                producto.Calificacion = Math.Round((producto.Calificacion * producto.Resenas + datos.NotaProducto) / resenas, 1, MidpointRounding.AwayFromZero);
                producto.Resenas = resenas;
                venta.Calificada = true;

                await _context.SaveChangesAsync();
                return Created($"/api/calificaciones/{calificacion.Id}", RespuestaApi.Exito("Calificación guardada.", Mapeo.DeCalificacion(calificacion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearCalificacion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo guardar la calificación."));
            }
        }
    }
}
