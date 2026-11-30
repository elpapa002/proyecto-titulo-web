using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // costos de despacho de cada emprendedor: por comuna o por peso, y si permite retiro en el local
    [ApiController]
    [Route("api/envios")]
    public class EnviosController : ControllerBase
    {
        private readonly AppDbContext _context;
        public EnviosController(AppDbContext context) => _context = context;

        // GET /api/vendedores/{vendedorId}/envios
        // lista los costos de despacho por comuna de un emprendedor
        // ruta: vendedorId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/vendedores/{vendedorId}/envios")]
        public async Task<IActionResult> GetCostosVendedor(int vendedorId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(vendedorId) is null)
                    return NotFound(RespuestaApi.Error("Vendedor no encontrado."));

                var costos = await _context.CostosEnvio
                    .Where(c => c.VendedorId == vendedorId)
                    .OrderBy(c => c.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Costos de envío obtenidos.", costos.Select(Mapeo.DeCostoEnvio).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCostosVendedor: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener los costos de envío."));
            }
        }

        // GET /api/vendedores/{vendedorId}/envios/configuracion
        // muestra como cobra el despacho el emprendedor (por comuna o por peso) y si tiene retiro en el local
        // ruta: vendedorId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        // la configuracion va antes que /envios/{comuna} para que "configuracion" no se lea como una comuna
        [HttpGet("/api/vendedores/{vendedorId}/envios/configuracion")]
        public async Task<IActionResult> GetConfiguracion(int vendedorId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(vendedorId) is null)
                    return NotFound(RespuestaApi.Error("Vendedor no encontrado."));
                var configuracion = await Envios.Configuracion(_context, vendedorId);
                return Ok(RespuestaApi.Exito("Configuración de envío obtenida.", Mapeo.DeConfiguracionEnvio(configuracion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetConfiguracion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo obtener la configuración de envío."));
            }
        }

        // PUT /api/vendedores/{vendedorId}/envios/configuracion
        // guarda la forma de cobrar el despacho y el retiro en el local (el emprendedor o el admin)
        // ruta: vendedorId
        // body: ConfiguracionEnvioDto (vendedorId, forma, costoBase, costoKilo, tamanoMaximo, retiroLocal,
        // direccionRetiro)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("/api/vendedores/{vendedorId}/envios/configuracion")]
        public async Task<IActionResult> GuardarConfiguracion(int vendedorId, ConfiguracionEnvioDto datos)
        {
            try
            {
                if (!this.Puede(vendedorId)) return this.SinPermiso();
                var vendedor = await _context.Usuarios.FindAsync(vendedorId);
                if (vendedor is null) return NotFound(RespuestaApi.Error("Vendedor no encontrado."));
                if (!vendedor.EsVendedor) return Conflict(RespuestaApi.Error("El usuario no tiene el rol Vendedor."));

                var errores = new List<string>();
                var direccion = (datos.DireccionRetiro ?? "").Trim();
                if (datos.RetiroLocal && direccion.Length < 5) errores.Add("Para permitir el retiro en el local indica la dirección de retiro.");
                if (datos.Forma == "Peso" && datos.CostoBase == 0 && datos.CostoKilo == 0)
                    errores.Add("Para cobrar según el peso indica el costo base o el costo por kilo adicional.");
                if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));

                var configuracion = await _context.ConfiguracionesEnvio.FindAsync(vendedorId);
                if (configuracion is null)
                {
                    configuracion = new ConfiguracionEnvio { VendedorId = vendedorId };
                    _context.ConfiguracionesEnvio.Add(configuracion);
                }
                configuracion.Forma = datos.Forma;
                configuracion.CostoBase = datos.CostoBase;
                configuracion.CostoKilo = datos.CostoKilo;
                configuracion.TamanoMaximo = (datos.TamanoMaximo ?? "").Trim();
                configuracion.RetiroLocal = datos.RetiroLocal;
                configuracion.DireccionRetiro = datos.RetiroLocal ? direccion : "";
                await _context.SaveChangesAsync();

                return Ok(RespuestaApi.Exito("Configuración de envío guardada.", Mapeo.DeConfiguracionEnvio(configuracion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GuardarConfiguracion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo guardar la configuración de envío."));
            }
        }

        // GET /api/vendedores/{vendedorId}/envios/{comuna}
        // calcula el costo y los dias de despacho a una comuna
        // ruta: vendedorId, comuna
        // query (opcional): peso
        // responde: 200 ok, 400 datos invalidos, 404 no existe, 500 error del servidor
        // ?peso=2.5 (kilos del pedido) se usa cuando el emprendedor cobra segun el peso
        [HttpGet("/api/vendedores/{vendedorId}/envios/{comuna}")]
        public async Task<IActionResult> CalcularEnvio(int vendedorId, string comuna, [FromQuery] decimal? peso)
        {
            try
            {
                if (peso != null && (peso < 0 || peso > 1000))
                    return BadRequest(RespuestaApi.Error("Datos inválidos.", new List<string> { "El peso debe estar entre 0 y 1000 kg." }));
                var calculo = await Envios.Calcular(_context, vendedorId, comuna, peso ?? 0);
                if (calculo is null) return NotFound(RespuestaApi.Error($"Este emprendedor no despacha a {comuna}."));
                return Ok(RespuestaApi.Exito("Costo de envío calculado.", calculo));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CalcularEnvio: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo calcular el costo de envío."));
            }
        }

        // POST /api/envios
        // agrega el costo de despacho a una comuna, que no se puede repetir
        // body: CostoEnvioCrearDto (vendedorId, comuna, costo, dias)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearCostoEnvio(CostoEnvioCrearDto datos)
        {
            try
            {
                if (!this.Puede(datos.VendedorId)) return this.SinPermiso("Solo puedes crear costos de envío a tu nombre.");
                var vendedor = await _context.Usuarios.FindAsync(datos.VendedorId);
                if (vendedor is null) return NotFound(RespuestaApi.Error("El vendedor no existe."));
                if (!vendedor.EsVendedor) return Conflict(RespuestaApi.Error("El usuario no tiene el rol Vendedor."));

                var comuna = datos.Comuna.Trim();
                if (await ComunaRepetida(datos.VendedorId, comuna, 0))
                    return Conflict(RespuestaApi.Error("Ya tienes un costo para esa comuna.", new List<string> { "comuna: ya tiene un costo de envío." }));

                var costo = new CostoEnvio { VendedorId = datos.VendedorId, Comuna = comuna, Costo = datos.Costo, Dias = datos.Dias };
                _context.CostosEnvio.Add(costo);
                await _context.SaveChangesAsync();

                return Created($"/api/envios/{costo.Id}", RespuestaApi.Exito("Costo de envío creado.", Mapeo.DeCostoEnvio(costo)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearCostoEnvio: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear el costo de envío."));
            }
        }

        // PUT /api/envios/{id}
        // cambia el costo o los dias de despacho de una comuna
        // ruta: id
        // body: CostoEnvioCrearDto (vendedorId, comuna, costo, dias)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarCostoEnvio(int id, CostoEnvioCrearDto datos)
        {
            try
            {
                var costo = await _context.CostosEnvio.FindAsync(id);
                if (costo is null) return NotFound(RespuestaApi.Error("Costo de envío no encontrado."));
                if (!this.Puede(costo.VendedorId)) return this.SinPermiso("Solo puedes cambiar tus propios costos de envío.");

                var comuna = datos.Comuna.Trim();
                if (await ComunaRepetida(costo.VendedorId, comuna, id))
                    return Conflict(RespuestaApi.Error("Ya tienes un costo para esa comuna.", new List<string> { "comuna: ya tiene un costo de envío." }));

                costo.Comuna = comuna;
                costo.Costo = datos.Costo;
                costo.Dias = datos.Dias;
                await _context.SaveChangesAsync();

                return Ok(RespuestaApi.Exito("Costo de envío actualizado.", Mapeo.DeCostoEnvio(costo)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ActualizarCostoEnvio: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo actualizar el costo de envío."));
            }
        }

        // DELETE /api/envios/{id}
        // quita una comuna de los despachos
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarCostoEnvio(int id)
        {
            try
            {
                var costo = await _context.CostosEnvio.FindAsync(id);
                if (costo is null) return NotFound(RespuestaApi.Error("Costo de envío no encontrado."));
                if (!this.Puede(costo.VendedorId)) return this.SinPermiso("Solo puedes eliminar tus propios costos de envío.");

                _context.CostosEnvio.Remove(costo);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Costo de envío eliminado correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarCostoEnvio: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar el costo de envío."));
            }
        }

        // dice si el emprendedor ya tiene esa comuna (sin importar mayusculas)
        private async Task<bool> ComunaRepetida(int vendedorId, string comuna, int idActual)
        {
            var buscada = comuna.ToLower();
            return await _context.CostosEnvio.AnyAsync(c => c.VendedorId == vendedorId && c.Comuna.ToLower() == buscada && c.Id != idActual);
        }
    }
}
