using CompraVenta.Api.Data;
using CompraVenta.Api.DTOs;
using CompraVenta.Api.Models;
using CompraVenta.Api.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompraVenta.Api.Controllers
{
    // cotizaciones: el cliente pide precio por uno o mas productos, el emprendedor responde
    // y el cliente la acepta o la rechaza
    [ApiController]
    [Route("api/cotizaciones")]
    public class CotizacionesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public CotizacionesController(AppDbContext context) => _context = context;

        // las cotizaciones que expiraron hace 45 dias o mas se eliminan antes de mostrar la lista
        private async Task EliminarAntiguas()
        {
            var hoy = Validaciones.Hoy();
            var limite = hoy.AddDays(-ReglasCotizacion.DiasParaEliminar);
            var antiguas = await _context.Cotizaciones
                .Where(c => c.Estado == "Respondida" && c.Vigencia != null && c.Vigencia <= limite)
                .ToListAsync();
            if (antiguas.Count == 0) return;
            var ids = antiguas.Select(c => c.Id).ToList();
            _context.DetallesCotizacion.RemoveRange(await _context.DetallesCotizacion.Where(d => ids.Contains(d.CotizacionId)).ToListAsync());
            _context.Cotizaciones.RemoveRange(antiguas);
            await _context.SaveChangesAsync();
        }

        // consulta base: cada cotizacion con su detalle, su cliente y su tienda
        private IQueryable<Cotizacion> ConsultaCotizaciones()
        {
            return _context.Cotizaciones
                .Include(c => c.Detalles)
                .Include(c => c.Cliente)
                .Include(c => c.Vendedor).ThenInclude(u => u.Compania);
        }

        // GET /api/clientes/{clienteId}/cotizaciones
        // lista las cotizaciones que pidio un cliente (antes se borran las que expiraron hace 45 dias)
        // ruta: clienteId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/clientes/{clienteId}/cotizaciones")]
        public async Task<IActionResult> GetCotizacionesCliente(int clienteId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(clienteId) is null)
                    return NotFound(RespuestaApi.Error("Cliente no encontrado."));

                await EliminarAntiguas();
                var cotizaciones = await ConsultaCotizaciones()
                    .Where(c => c.ClienteId == clienteId)
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Cotizaciones obtenidas.", cotizaciones.Select(Mapeo.DeCotizacion).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCotizacionesCliente: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las cotizaciones."));
            }
        }

        // GET /api/vendedores/{vendedorId}/cotizaciones
        // lista las cotizaciones que recibio un emprendedor
        // ruta: vendedorId
        // responde: 200 ok, 404 no existe, 500 error del servidor
        [HttpGet("/api/vendedores/{vendedorId}/cotizaciones")]
        public async Task<IActionResult> GetCotizacionesVendedor(int vendedorId)
        {
            try
            {
                if (await _context.Usuarios.FindAsync(vendedorId) is null)
                    return NotFound(RespuestaApi.Error("Vendedor no encontrado."));

                await EliminarAntiguas();
                var cotizaciones = await ConsultaCotizaciones()
                    .Where(c => c.VendedorId == vendedorId)
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();
                return Ok(RespuestaApi.Exito("Cotizaciones recibidas obtenidas.", cotizaciones.Select(Mapeo.DeCotizacion).ToList()));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCotizacionesVendedor: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudieron obtener las cotizaciones."));
            }
        }

        // POST /api/cotizaciones
        // el cliente pide una cotizacion de uno o varios productos (desde el producto o desde el carro), con la
        // talla o color si corresponde; se guarda con su detalle en una transaccion y se avisa al emprendedor
        // body: CotizacionCrearDto (clienteId, vendedorId, items, mensaje, fechaRequerida)
        // responde: 201 creado, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPost]
        public async Task<IActionResult> CrearCotizacion(CotizacionCrearDto datos)
        {
            try
            {
                var errores = new List<string>();
                if (datos.Items.Any(i => i.ProductoId == null)) errores.Add("Cada producto debe indicar su productoId.");
                DateOnly? fechaRequerida = null;
                if (!string.IsNullOrEmpty(datos.FechaRequerida))
                {
                    if (!Validaciones.LeerFecha(datos.FechaRequerida, out var fecha)) errores.Add("La fecha requerida debe tener el formato AAAA-MM-DD.");
                    else if (fecha < Validaciones.Hoy()) errores.Add("La fecha requerida no puede ser pasada.");
                    else fechaRequerida = fecha;
                }
                if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));

                if (!this.Puede(datos.ClienteId)) return this.SinPermiso("Solo puedes pedir cotizaciones a tu nombre.");
                var cliente = await _context.Usuarios.FindAsync(datos.ClienteId);
                if (cliente is null) return NotFound(RespuestaApi.Error("El cliente no existe."));

                var vendedor = await _context.Usuarios.FindAsync(datos.VendedorId);
                if (vendedor is null) return NotFound(RespuestaApi.Error("El vendedor no existe."));
                if (!vendedor.EsVendedor) return Conflict(RespuestaApi.Error("El usuario no tiene el rol Vendedor."));
                if (datos.ClienteId == datos.VendedorId) return Conflict(RespuestaApi.Error("No puedes pedirte una cotización a ti mismo."));

                var ids = datos.Items.Select(i => i.ProductoId.Value).ToList();
                var productos = await _context.Productos.Include(p => p.Variantes).Where(p => ids.Contains(p.Id)).ToListAsync();
                foreach (var item in datos.Items)
                {
                    var producto = productos.FirstOrDefault(p => p.Id == item.ProductoId);
                    if (producto is null) return NotFound(RespuestaApi.Error($"El producto {item.ProductoId} no existe."));
                    if (producto.VendedorId != datos.VendedorId) return Conflict(RespuestaApi.Error($"{producto.Nombre} no pertenece a este vendedor."));
                    if (item.VarianteId != null && !producto.Variantes.Any(v => v.Id == item.VarianteId))
                        return NotFound(RespuestaApi.Error($"La variante {item.VarianteId} no existe en {producto.Nombre}."));
                }

                using var transaccion = await _context.Database.BeginTransactionAsync();

                var cotizacion = new Cotizacion
                {
                    ClienteId = datos.ClienteId,
                    VendedorId = datos.VendedorId,
                    Fecha = Validaciones.Hoy(),
                    Mensaje = datos.Mensaje.Trim(),
                    FechaRequerida = fechaRequerida,
                    Estado = "Pendiente",
                    RespuestaTotal = null,
                    RespuestaComentario = "",
                    RespuestaFecha = null,
                    Vigencia = null
                };
                _context.Cotizaciones.Add(cotizacion);
                await _context.SaveChangesAsync();

                foreach (var item in datos.Items)
                {
                    var producto = productos.First(p => p.Id == item.ProductoId);
                    // si eligio talla o color, el nombre queda como "Poleron (Talla M · Azul)", igual que en las ventas
                    var variante = producto.Variantes.FirstOrDefault(v => v.Id == item.VarianteId);
                    var nombre = variante == null ? producto.Nombre : $"{producto.Nombre} ({variante.Texto()})";
                    _context.DetallesCotizacion.Add(new DetalleCotizacion
                    {
                        CotizacionId = cotizacion.Id,
                        ProductoId = producto.Id,
                        Nombre = nombre.Length > 150 ? nombre.Substring(0, 150) : nombre,
                        Cantidad = item.Cantidad,
                        Precio = null
                    });
                }

                _context.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = datos.VendedorId,
                    Texto = $"{Nombres.Corto(cliente)} te pidió una cotización.",
                    Fecha = Validaciones.Hoy(),
                    Leida = false,
                    Ruta = "/mi-tienda/cotizaciones"
                });

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                var creada = await ConsultaCotizaciones().FirstAsync(c => c.Id == cotizacion.Id);
                return Created($"/api/cotizaciones/{cotizacion.Id}", RespuestaApi.Exito("Cotización enviada.", Mapeo.DeCotizacion(creada)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CrearCotizacion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo crear la cotización."));
            }
        }

        // PUT /api/cotizaciones/{id}/respuesta
        // el emprendedor pone el precio de cada producto y el total; queda vigente 15 dias
        // ruta: id
        // body: ResponderCotizacionDto (precios, total, comentario)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("{id}/respuesta")]
        public async Task<IActionResult> ResponderCotizacion(int id, ResponderCotizacionDto datos)
        {
            try
            {
                var cotizacion = await ConsultaCotizaciones().FirstOrDefaultAsync(c => c.Id == id);
                if (cotizacion is null) return NotFound(RespuestaApi.Error("Cotización no encontrada."));
                if (!this.Puede(cotizacion.VendedorId)) return this.SinPermiso("Solo el emprendedor al que se la pidieron puede responderla.");

                var errores = new List<string>();
                foreach (var precio in datos.Precios)
                {
                    if (!cotizacion.Detalles.Any(d => d.ProductoId == precio.ProductoId))
                        errores.Add($"El producto {precio.ProductoId} no está en la cotización.");
                }
                foreach (var detalle in cotizacion.Detalles)
                {
                    if (!datos.Precios.Any(p => p.ProductoId == detalle.ProductoId))
                        errores.Add($"Falta el precio de {detalle.Nombre}.");
                }
                if (errores.Count > 0) return BadRequest(RespuestaApi.Error("Datos inválidos.", errores));

                if (cotizacion.Estado == "Aceptada" || cotizacion.Estado == "Rechazada")
                    return Conflict(RespuestaApi.Error("La cotización ya fue aceptada o rechazada y no se puede responder."));

                foreach (var detalle in cotizacion.Detalles)
                {
                    detalle.Precio = datos.Precios.First(p => p.ProductoId == detalle.ProductoId).Precio;
                }
                cotizacion.Estado = "Respondida";
                cotizacion.RespuestaTotal = datos.Total;
                cotizacion.RespuestaComentario = (datos.Comentario ?? "").Trim();
                cotizacion.RespuestaFecha = Validaciones.Hoy();
                cotizacion.Vigencia = Validaciones.Hoy().AddDays(ReglasCotizacion.DiasVigencia);

                _context.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = cotizacion.ClienteId,
                    Texto = $"{Nombres.Tienda(cotizacion.Vendedor)} respondió tu cotización.",
                    Fecha = Validaciones.Hoy(),
                    Leida = false,
                    Ruta = "/tienda/cotizaciones"
                });

                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Cotización respondida.", Mapeo.DeCotizacion(cotizacion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ResponderCotizacion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo responder la cotización."));
            }
        }

        // PUT /api/cotizaciones/{id}/estado
        // el cliente acepta o rechaza una cotizacion respondida; si expiro se acepta con el precio reajustado
        // ruta: id
        // body: EstadoDto (estado)
        // responde: 200 ok, 400 datos invalidos, 403 sin permiso, 404 no existe, 409 conflicto,
        // 500 error del servidor
        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, EstadoDto datos)
        {
            try
            {
                var cotizacion = await ConsultaCotizaciones().FirstOrDefaultAsync(c => c.Id == id);
                if (cotizacion is null) return NotFound(RespuestaApi.Error("Cotización no encontrada."));
                if (!this.Puede(cotizacion.ClienteId)) return this.SinPermiso("Solo el cliente que pidió la cotización puede aceptarla o rechazarla.");

                if (datos.Estado != "Aceptada" && datos.Estado != "Rechazada")
                    return BadRequest(RespuestaApi.Error("Datos inválidos.", new List<string> { "El estado debe ser Aceptada o Rechazada." }));

                if (cotizacion.Estado != "Respondida")
                    return Conflict(RespuestaApi.Error("Solo puedes aceptar o rechazar una cotización que ya fue respondida."));
                if (ReglasCotizacion.DebeEliminarse(cotizacion))
                    return Conflict(RespuestaApi.Error("La cotización expiró hace más de 45 días y ya no se puede aceptar."));

                // si expiro, se acepta con los precios reajustados
                var semanas = ReglasCotizacion.Semanas(cotizacion);
                if (datos.Estado == "Aceptada" && semanas > 0)
                {
                    cotizacion.RespuestaTotal = ReglasCotizacion.Reajustar(cotizacion.RespuestaTotal ?? 0, semanas);
                    foreach (var detalle in cotizacion.Detalles.Where(d => d.Precio != null))
                    {
                        detalle.Precio = ReglasCotizacion.Reajustar(detalle.Precio.Value, semanas);
                    }
                }

                cotizacion.Estado = datos.Estado;

                _context.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = cotizacion.VendedorId,
                    Texto = $"{Nombres.Corto(cotizacion.Cliente)} marcó su cotización como '{datos.Estado}'.",
                    Fecha = Validaciones.Hoy(),
                    Leida = false,
                    Ruta = "/mi-tienda/cotizaciones"
                });

                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Estado de la cotización actualizado.", Mapeo.DeCotizacion(cotizacion)));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CambiarEstado: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo cambiar el estado de la cotización."));
            }
        }

        // DELETE /api/cotizaciones/{id}
        // borra una cotizacion con su detalle (el cliente, el emprendedor o el admin)
        // ruta: id
        // responde: 200 ok, 403 sin permiso, 404 no existe, 500 error del servidor
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarCotizacion(int id)
        {
            try
            {
                var cotizacion = await _context.Cotizaciones.FindAsync(id);
                if (cotizacion is null) return NotFound(RespuestaApi.Error("Cotización no encontrada."));
                if (!this.Puede(cotizacion.ClienteId) && !this.Puede(cotizacion.VendedorId)) return this.SinPermiso();


                var detalles = await _context.DetallesCotizacion.Where(d => d.CotizacionId == id).ToListAsync();
                _context.DetallesCotizacion.RemoveRange(detalles);
                _context.Cotizaciones.Remove(cotizacion);
                await _context.SaveChangesAsync();
                return Ok(RespuestaApi.Exito("Cotización eliminada correctamente.", null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EliminarCotizacion: {ex.Message}");
                return StatusCode(500, RespuestaApi.Error("No se pudo eliminar la cotización."));
            }
        }
    }
}
