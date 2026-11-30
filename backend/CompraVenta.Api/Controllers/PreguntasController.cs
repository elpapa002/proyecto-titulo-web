using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // preguntas de los clientes en una publicacion y la respuesta del emprendedor
    [ApiController]
    [Route("api/preguntas")]
    public class PreguntasController : ControllerBase
    {
        private readonly AppDbContext _context;
        public PreguntasController(AppDbContext context) => _context = context;

        // consulta base: cada pregunta con su cliente y su producto
        private IQueryable<Pregunta> ConsultaPreguntas()
        {
            return _context.Preguntas
                .Include(p => p.Cliente)
                .Include(p => p.Producto);
        }

        // GET /api/productos/{productoId}/preguntas
        // lista las preguntas de una publicacion
        // ruta: productoId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/productos/{productoId}/preguntas")]
        public async Task<IActionResult> GetPreguntasProducto(int productoId)
        {
            try
            {
                if (await _context.Productos.FindAsync(productoId) is null)
                    return NotFound(RespuestaApi.Error("No existe la publicación."));

                var preguntas = await ConsultaPreguntas()
                    .Where(p => p.ProductoId == productoId)
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Preguntas obtenidas.", preguntas.Select(Mapeo.DePregunta).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPreguntasProducto: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las preguntas."));
            }
        }

        // GET /api/vendedores/{vendedorId}/preguntas
        // lista las preguntas que le hicieron a un emprendedor en todas sus publicaciones
        // ruta: vendedorId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/vendedores/{vendedorId}/preguntas")]
        public async Task<IActionResult> GetPreguntasVendedor(int vendedorId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(vendedorId) is null)
                    return NotFound(RespuestaApi.Error("Vendedor no encontrado."));

                var preguntas = await ConsultaPreguntas()
                    .Where(p => p.Producto.VendedorId == vendedorId)
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Preguntas recibidas obtenidas.", preguntas.Select(Mapeo.DePregunta).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPreguntasVendedor: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las preguntas."));
            }
        }

        // POST /api/productos/{productoId}/preguntas
        // un cliente pregunta en una publicacion que no es suya y se le avisa al emprendedor
        // ruta: productoId
        // body: PreguntaCrearDto (productoId, clienteId, texto)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost("/api/productos/{productoId}/preguntas")]
        public async Task<IActionResult> CrearPregunta(int productoId, PreguntaCrearDto datos)
        {
            try
            {
                var producto = await _context.Productos.FindAsync(productoId);
                if (producto is null) return NotFound(RespuestaApi.Error("No existe la publicación."));

                if (!this.Puede(datos.ClienteId)) return this.SinPermiso("Solo puedes preguntar a tu nombre.");
                var cliente = await _context.Usuarios.FindAsync(datos.ClienteId);
                if (cliente is null) return NotFound(RespuestaApi.Error("El cliente no existe."));
                if (producto.VendedorId == datos.ClienteId)
                    return Conflict(RespuestaApi.Error("No puedes hacer preguntas en tu propia publicación."));

                var pregunta = new Pregunta
                {
                    ProductoId = productoId,
                    Producto = producto,
                    ClienteId = datos.ClienteId,
                    Cliente = cliente,
                    Texto = datos.Texto.Trim(),
                    Fecha = Validaciones.Hoy(),
                    Respuesta = "",
                    FechaRespuesta = null
                };
                _context.Preguntas.Add(pregunta);

                _context.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = producto.VendedorId,
                    Texto = $"Tienes una pregunta nueva en {producto.Nombre}.",
                    Fecha = Validaciones.Hoy(),
                    Leida = false,
                    Ruta = "/mi-tienda/preguntas"
                });

                await _context.SaveChangesAsync();
                return Created($"/api/preguntas/{pregunta.Id}", RespuestaApi.Exito("Pregunta enviada.", Mapeo.DePregunta(pregunta)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearPregunta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo enviar la pregunta."));
            }
        }

        // PUT /api/preguntas/{id}
        // el dueño de la publicacion responde y se le avisa al cliente
        // ruta: id
        // body: RespuestaPreguntaDto (respuesta)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ResponderPregunta(int id, RespuestaPreguntaDto datos)
        {
            try
            {
                var pregunta = await ConsultaPreguntas().FirstOrDefaultAsync(p => p.Id == id);
                if (pregunta is null) return NotFound(RespuestaApi.Error("Pregunta no encontrada."));
                if (!this.Puede(pregunta.Producto.VendedorId)) return this.SinPermiso("Solo el dueño de la publicación puede responder.");

                pregunta.Respuesta = datos.Respuesta.Trim();
                pregunta.FechaRespuesta = Validaciones.Hoy();

                _context.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = pregunta.ClienteId,
                    Texto = "El vendedor respondió tu pregunta.",
                    Fecha = Validaciones.Hoy(),
                    Leida = false,
                    Ruta = $"/tienda/producto/{pregunta.ProductoId}"
                });

                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Pregunta respondida.", Mapeo.DePregunta(pregunta)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ResponderPregunta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo responder la pregunta."));
            }
        }

        // DELETE /api/preguntas/{id}
        // borra una pregunta (quien pregunto, el dueño de la publicacion o el admin)
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarPregunta(int id)
        {
            try
            {
                var pregunta = await ConsultaPreguntas().FirstOrDefaultAsync(p => p.Id == id);
                if (pregunta is null) return NotFound(RespuestaApi.Error("Pregunta no encontrada."));
                // la puede borrar quien pregunto o el dueño de la publicacion
                if (!this.Puede(pregunta.ClienteId) && !this.Puede(pregunta.Producto.VendedorId)) return this.SinPermiso();

                _context.Preguntas.Remove(pregunta);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Pregunta eliminada correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarPregunta: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la pregunta."));
            }
        }
    }
}
