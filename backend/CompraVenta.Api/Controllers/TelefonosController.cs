using System.Text.RegularExpressions;
using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // telefonos de cada persona (formato +56 9 y 8 digitos)
    [ApiController]
    [Route("api/telefonos")]
    public class TelefonosController : ControllerBase
    {
        private readonly AppDbContext _context;
        public TelefonosController(AppDbContext context) => _context = context;

        // GET /api/usuarios/{usuarioId}/telefonos
        // lista los telefonos de una persona
        // ruta: usuarioId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/usuarios/{usuarioId}/telefonos")]
        public async Task<IActionResult> GetTelefonosUsuario(int usuarioId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(usuarioId) is null)
                    return NotFound(RespuestaApi.Error("Usuario no encontrado."));

                var telefonos = await _context.Telefonos
                    .Where(t => t.UsuarioId == usuarioId)
                    .OrderBy(t => t.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Teléfonos obtenidos.", telefonos.Select(Mapeo.DeTelefono).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTelefonosUsuario: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener los teléfonos."));
            }
        }

        // POST /api/telefonos
        // agrega un telefono, que no puede ser el de otra persona
        // body: TelefonoCrearDto (usuarioId, numero)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearTelefono(TelefonoCrearDto datos)
        {
            try
            {
                var problema = RevisarNumero(datos.Numero);
                if (problema != null) return problema;

                if (!this.Puede(datos.UsuarioId)) return this.SinPermiso();
                if (await _context.Usuarios.FindAsync(datos.UsuarioId) is null)
                    return NotFound(RespuestaApi.Error("El usuario no existe."));

                if (await TelefonoRepetido(datos.Numero, 0))
                    return Conflict(RespuestaApi.Error("Ese teléfono ya pertenece a otra persona.", new List<string> { "numero: ya está registrado." }));

                var telefono = new Telefono { UsuarioId = datos.UsuarioId, Numero = datos.Numero.Trim() };
                _context.Telefonos.Add(telefono);
                await _context.SaveChangesAsync();

                return Created($"/api/telefonos/{telefono.Id}", RespuestaApi.Exito("Teléfono creado.", Mapeo.DeTelefono(telefono)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearTelefono: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear el teléfono."));
            }
        }

        // PUT /api/telefonos/{id}
        // cambia un telefono (solo su dueño o el admin)
        // ruta: id
        // body: TelefonoCrearDto (usuarioId, numero)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarTelefono(int id, TelefonoCrearDto datos)
        {
            try
            {
                var telefono = await _context.Telefonos.FindAsync(id);
                if (telefono is null) return NotFound(RespuestaApi.Error("Teléfono no encontrado."));
                if (!this.Puede(telefono.UsuarioId)) return this.SinPermiso();

                var problema = RevisarNumero(datos.Numero);
                if (problema != null) return problema;

                if (await TelefonoRepetido(datos.Numero, id))
                    return Conflict(RespuestaApi.Error("Ese teléfono ya pertenece a otra persona.", new List<string> { "numero: ya está registrado." }));

                telefono.Numero = datos.Numero.Trim();
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Teléfono actualizado.", Mapeo.DeTelefono(telefono)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ActualizarTelefono: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar el teléfono."));
            }
        }

        // DELETE /api/telefonos/{id}
        // borra un telefono (solo su dueño o el admin)
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarTelefono(int id)
        {
            try
            {
                var telefono = await _context.Telefonos.FindAsync(id);
                if (telefono is null) return NotFound(RespuestaApi.Error("Teléfono no encontrado."));
                if (!this.Puede(telefono.UsuarioId)) return this.SinPermiso();

                _context.Telefonos.Remove(telefono);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Teléfono eliminado correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarTelefono: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar el teléfono."));
            }
        }

        // revisa que el numero sea +56 9 seguido de 8 digitos
        private IActionResult RevisarNumero(string numero)
        {
            var sinEspacios = (numero ?? "").Replace(" ", "");
            if (!Regex.IsMatch(sinEspacios, @"^\+569\d{8}$"))
                return BadRequest(RespuestaApi.Error("Datos inválidos.", new List<string> { "El teléfono debe ser +56 9 seguido de 8 dígitos." }));
            return null;
        }

        // dice si el numero ya lo tiene otra persona (se comparan solo los digitos)
        private async Task<bool> TelefonoRepetido(string numero, int idActual)
        {
            var digitos = Validaciones.SoloDigitos(numero);
            var otros = await _context.Telefonos.Where(t => t.Id != idActual).ToListAsync();
            return otros.Any(t => Validaciones.SoloDigitos(t.Numero) == digitos);
        }
    }
}
