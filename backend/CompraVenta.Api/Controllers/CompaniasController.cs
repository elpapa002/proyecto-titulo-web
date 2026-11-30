using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // CRUD de compañias (empresas de los emprendedores).
    // crear, editar y borrar solo lo puede hacer el administrador (lo revisa Program.cs)
    [ApiController]
    [Route("api/companias")]
    public class CompaniasController : ControllerBase
    {
        private readonly AppDbContext _context;
        public CompaniasController(AppDbContext context) => _context = context;

        // GET /api/companias
        // lista todas las compañias
        // no recibe datos
        // responde: 200 ok, 500 error del servidor
        [HttpGet]
        public async Task<IActionResult> GetCompanias()
        {
            try
            {
                var companias = await _context.Companias.OrderBy(c => c.Id).ToListAsync();
                return Ok(RespuestaApi.Exito("Compañías obtenidas.", companias.Select(Mapeo.DeCompania).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCompanias: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las compañías."));
            }
        }

        // GET /api/companias/{id}
        // muestra una compañia
        // ruta: id
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCompania(int id)
        {
            try
            {
                var compania = await _context.Companias.FindAsync(id);
                if (compania is null) return NotFound(RespuestaApi.Error("Compañía no encontrada."));
                return Ok(RespuestaApi.Exito("Compañía encontrada.", Mapeo.DeCompania(compania)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCompania: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo obtener la compañía."));
            }
        }

        // POST /api/companias
        // crea una compañia; el RUT tiene que ser valido y no repetirse (solo admin)
        // body: CompaniaCrearDto (rut, nombre, personas, telefono, correo, sitioWeb, direccion)
        // responde: 201 creado, 400 datos invalidos, 409 conflicto, 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearCompania(CompaniaCrearDto datos)
        {
            try
            {
                var errores = ValidarCompania(datos);
                if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));

                var rut = Rut.Formatear(datos.Rut);
                if (await _context.Companias.AnyAsync(c => c.Rut == rut))
                    return Conflict(RespuestaApi.Error("Ya existe una compañía con este RUT.", new List<string> { "rut: ya existe una compañía con ese RUT." }));

                var compania = new Compania { Rut = rut };
                CopiarDatos(compania, datos);
                _context.Companias.Add(compania);
                await _context.SaveChangesAsync();

                return Created($"/api/companias/{compania.Id}", RespuestaApi.Exito("Compañía creada.", Mapeo.DeCompania(compania)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearCompania: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear la compañía."));
            }
        }

        // PUT /api/companias/{id}
        // edita una compañia (solo admin)
        // ruta: id
        // body: CompaniaCrearDto (rut, nombre, personas, telefono, correo, sitioWeb, direccion)
        // responde: 200 ok, 400 datos invalidos, 404 no existe, 409 conflicto, 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarCompania(int id, CompaniaCrearDto datos)
        {
            try
            {
                var compania = await _context.Companias.FindAsync(id);
                if (compania is null) return NotFound(RespuestaApi.Error("Compañía no encontrada."));

                var errores = ValidarCompania(datos);
                if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));

                var rut = Rut.Formatear(datos.Rut);
                if (await _context.Companias.AnyAsync(c => c.Rut == rut && c.Id != id))
                    return Conflict(RespuestaApi.Error("Ya existe una compañía con este RUT.", new List<string> { "rut: ya existe una compañía con ese RUT." }));

                compania.Rut = rut;
                CopiarDatos(compania, datos);
                await _context.SaveChangesAsync();

                return Ok(RespuestaApi.Exito("Compañía actualizada.", Mapeo.DeCompania(compania)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ActualizarCompania: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar la compañía."));
            }
        }

        // DELETE /api/companias/{id}
        // borra una compañia y los usuarios que estaban en ella quedan sin compañia (solo admin)
        // ruta: id
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarCompania(int id)
        {
            try
            {
                var compania = await _context.Companias.FindAsync(id);
                if (compania is null) return NotFound(RespuestaApi.Error("Compañía no encontrada."));

                var usuarios = await _context.Usuarios.Where(u => u.CompaniaId == id).ToListAsync();
                foreach (var usuario in usuarios)
                {
                    usuario.CompaniaId = null;
                }

                _context.Companias.Remove(compania);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Compañía eliminada correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarCompania: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la compañía."));
            }
        }

        // revisa el RUT y que el telefono tenga al menos 8 digitos
        private static List<string> ValidarCompania(CompaniaCrearDto datos)
        {
            var errores = new List<string>();
            if (!Rut.EsValido(datos.Rut)) errores.Add("El RUT no es válido. Revisa el dígito verificador.");
            if (Validaciones.SoloDigitos(datos.Telefono).Length < 8) errores.Add("El teléfono debe tener al menos 8 dígitos.");
            return errores;
        }

        // pasa los datos del formulario a la compañia, sin espacios de mas
        private static void CopiarDatos(Compania compania, CompaniaCrearDto datos)
        {
            compania.Nombre = datos.Nombre.Trim();
            compania.Personas = datos.Personas;
            compania.Telefono = datos.Telefono.Trim();
            compania.Correo = datos.Correo.Trim().ToLower();
            compania.SitioWeb = (datos.SitioWeb ?? "").Trim();
            compania.Direccion = (datos.Direccion ?? "").Trim();
        }
    }
}
