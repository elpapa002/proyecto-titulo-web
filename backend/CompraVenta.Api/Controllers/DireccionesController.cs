using System.Text.RegularExpressions;
using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // direcciones de despacho de cada persona; siempre queda una como principal
    [ApiController]
    [Route("api/direcciones")]
    public class DireccionesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public DireccionesController(AppDbContext context) => _context = context;

        // GET /api/usuarios/{usuarioId}/direcciones
        // lista las direcciones de una persona
        // ruta: usuarioId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/usuarios/{usuarioId}/direcciones")]
        public async Task<IActionResult> GetDireccionesUsuario(int usuarioId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(usuarioId) is null)
                    return NotFound(RespuestaApi.Error("Usuario no encontrado."));

                var direcciones = await _context.Direcciones
                    .Where(d => d.UsuarioId == usuarioId)
                    .OrderBy(d => d.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Direcciones obtenidas.", direcciones.Select(Mapeo.DeDireccion).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetDireccionesUsuario: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las direcciones."));
            }
        }

        // POST /api/direcciones
        // agrega una direccion; si es la primera o viene como principal, las otras dejan de ser principal
        // body: DireccionCrearDto (usuarioId, calle, numero, comuna, codigoPostal, principal)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearDireccion(DireccionCrearDto datos)
        {
            try
            {
                var problema = RevisarDireccion(datos);
                if (problema != null) return problema;

                if (!this.Puede(datos.UsuarioId)) return this.SinPermiso();
                if (await _context.Usuarios.FindAsync(datos.UsuarioId) is null)
                    return NotFound(RespuestaApi.Error("El usuario no existe."));

                var propias = await _context.Direcciones.Where(d => d.UsuarioId == datos.UsuarioId).ToListAsync();
                var direccion = new Direccion
                {
                    UsuarioId = datos.UsuarioId,
                    Calle = datos.Calle.Trim(),
                    Numero = datos.Numero.Trim().ToUpper(),
                    Comuna = datos.Comuna.Trim(),
                    CodigoPostal = (datos.CodigoPostal ?? "").Trim(),
                    Principal = propias.Count == 0 || datos.Principal
                };

                if (direccion.Principal)
                {
                    foreach (var otra in propias)
                    {
                        otra.Principal = false;
                    }
                }

                _context.Direcciones.Add(direccion);
                await _context.SaveChangesAsync();

                return Created($"/api/direcciones/{direccion.Id}", RespuestaApi.Exito("Dirección creada.", Mapeo.DeDireccion(direccion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearDireccion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear la dirección."));
            }
        }

        // PUT /api/direcciones/{id}
        // cambia una direccion (solo su dueño o el admin)
        // ruta: id
        // body: DireccionCrearDto (usuarioId, calle, numero, comuna, codigoPostal, principal)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarDireccion(int id, DireccionCrearDto datos)
        {
            try
            {
                var direccion = await _context.Direcciones.FindAsync(id);
                if (direccion is null) return NotFound(RespuestaApi.Error("Dirección no encontrada."));
                if (!this.Puede(direccion.UsuarioId)) return this.SinPermiso();

                var problema = RevisarDireccion(datos);
                if (problema != null) return problema;

                direccion.Calle = datos.Calle.Trim();
                direccion.Numero = datos.Numero.Trim().ToUpper();
                direccion.Comuna = datos.Comuna.Trim();
                direccion.CodigoPostal = (datos.CodigoPostal ?? "").Trim();

                if (datos.Principal && !direccion.Principal)
                {
                    var otras = await _context.Direcciones.Where(d => d.UsuarioId == direccion.UsuarioId && d.Id != id).ToListAsync();
                    foreach (var otra in otras)
                    {
                        otra.Principal = false;
                    }
                    direccion.Principal = true;
                }

                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Dirección actualizada.", Mapeo.DeDireccion(direccion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ActualizarDireccion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar la dirección."));
            }
        }

        // DELETE /api/direcciones/{id}
        // borra una direccion; no se puede borrar la ultima y si era la principal pasa a serlo otra
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 409 conflicto, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarDireccion(int id)
        {
            try
            {
                var direccion = await _context.Direcciones.FindAsync(id);
                if (direccion is null) return NotFound(RespuestaApi.Error("Dirección no encontrada."));
                if (!this.Puede(direccion.UsuarioId)) return this.SinPermiso();

                var otras = await _context.Direcciones
                    .Where(d => d.UsuarioId == direccion.UsuarioId && d.Id != id)
                    .OrderBy(d => d.Id)
                    .ToListAsync();
                if (otras.Count == 0)
                    return Conflict(RespuestaApi.Error("Debes tener al menos una dirección de despacho."));

                if (direccion.Principal) otras[0].Principal = true;

                _context.Direcciones.Remove(direccion);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Dirección eliminada correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarDireccion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la dirección."));
            }
        }

        // revisa el largo de la calle y que el numero sea solo digitos o S/N
        private IActionResult RevisarDireccion(DireccionCrearDto datos)
        {
            var errores = new List<string>();
            var calle = datos.Calle.Trim();
            var numero = datos.Numero.Trim().ToUpper();
            if (calle.Length < 3 || calle.Length > 80) errores.Add("La calle debe tener entre 3 y 80 caracteres.");
            if (!Regex.IsMatch(numero, @"^\d{1,6}$") && numero != "S/N") errores.Add("El número debe tener solo dígitos, o S/N si no tiene número.");
            if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));
            return null;
        }
    }
}
