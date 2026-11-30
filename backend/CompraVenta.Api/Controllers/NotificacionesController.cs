using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // avisos que le llegan a cada persona (venta nueva, pregunta, oferta, etc.)
    [ApiController]
    [Route("api/notificaciones")]
    public class NotificacionesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public NotificacionesController(AppDbContext context) => _context = context;

        // GET /api/usuarios/{usuarioId}/notificaciones
        // lista los avisos de una persona, del mas nuevo al mas antiguo
        // ruta: usuarioId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/usuarios/{usuarioId}/notificaciones")]
        public async Task<IActionResult> GetNotificaciones(int usuarioId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(usuarioId) is null)
                    return NotFound(RespuestaApi.Error("Usuario no encontrado."));

                var notificaciones = await _context.Notificaciones
                    .Where(n => n.UsuarioId == usuarioId)
                    .OrderByDescending(n => n.Fecha).ThenByDescending(n => n.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Notificaciones obtenidas.", notificaciones.Select(Mapeo.DeNotificacion).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetNotificaciones: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las notificaciones."));
            }
        }

        // PUT /api/usuarios/{usuarioId}/notificaciones
        // marca todos los avisos de la persona como leidos o no leidos
        // ruta: usuarioId
        // body: NotificacionEditarDto (leida)
        // responde: 200 ok, 400 datos invalidos, 404 no existe, 500 error del servidor
        [HttpPut("/api/usuarios/{usuarioId}/notificaciones")]
        public async Task<IActionResult> MarcarTodas(int usuarioId, NotificacionEditarDto datos)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(usuarioId) is null)
                    return NotFound(RespuestaApi.Error("Usuario no encontrado."));

                var notificaciones = await _context.Notificaciones.Where(n => n.UsuarioId == usuarioId).ToListAsync();
                foreach (var notificacion in notificaciones)
                {
                    notificacion.Leida = datos.Leida;
                }
                await _context.SaveChangesAsync();

                return Ok(RespuestaApi.Exito("Notificaciones actualizadas.", new { usuarioId }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en MarcarTodas: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron actualizar las notificaciones."));
            }
        }

        // PUT /api/notificaciones/{id}
        // marca un aviso como leido o no leido (solo su dueño o el admin)
        // ruta: id
        // body: NotificacionEditarDto (leida)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> MarcarLeida(int id, NotificacionEditarDto datos)
        {
            try
            {
                var notificacion = await _context.Notificaciones.FindAsync(id);
                if (notificacion is null) return NotFound(RespuestaApi.Error("Notificación no encontrada."));
                if (!this.Puede(notificacion.UsuarioId)) return this.SinPermiso();

                notificacion.Leida = datos.Leida;
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Notificación actualizada.", Mapeo.DeNotificacion(notificacion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en MarcarLeida: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar la notificación."));
            }
        }

        // DELETE /api/notificaciones/{id}
        // borra un aviso (solo su dueño o el admin)
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarNotificacion(int id)
        {
            try
            {
                var notificacion = await _context.Notificaciones.FindAsync(id);
                if (notificacion is null) return NotFound(RespuestaApi.Error("Notificación no encontrada."));
                if (!this.Puede(notificacion.UsuarioId)) return this.SinPermiso();

                _context.Notificaciones.Remove(notificacion);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Aviso eliminado correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarNotificacion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la notificación."));
            }
        }
    }
}
