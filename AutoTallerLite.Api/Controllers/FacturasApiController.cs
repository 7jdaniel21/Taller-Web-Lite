using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/facturas")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class FacturasApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FacturaListadoDto>>> Listar(
        [FromQuery] string? estado = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.Facturas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoTrim = estado.Trim();
            consulta = consulta.Where(f => f.Estado == estadoTrim);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            var limpio = termino.TrimStart('#');
            var esNumero = int.TryParse(limpio, out var numero);

            consulta = consulta.Where(f =>
                f.NumeroFactura.Contains(t) ||
                f.NombreCliente.Contains(t) ||
                (f.RTNCliente != null && f.RTNCliente.Contains(t)) ||
                f.AutorizacionCAI.CodigoCAI.Contains(t) ||
                (esNumero && f.OrdenId == numero));
        }

        var registros = await consulta
            .OrderByDescending(f => f.FechaEmision)
            .ThenByDescending(f => f.FacturaId)
            .Select(f => new FacturaListadoDto
            {
                FacturaId = f.FacturaId,
                NumeroFactura = f.NumeroFactura,
                FechaEmision = f.FechaEmision,
                OrdenId = f.OrdenId,
                ClienteId = f.ClienteId,
                NombreCliente = f.NombreCliente,
                RTNCliente = f.RTNCliente,
                CodigoCAI = f.AutorizacionCAI.CodigoCAI,
                Subtotal = f.Subtotal,
                DescuentoTotal = f.DescuentoTotal,
                ImpuestoTotal = f.ImpuestoTotal,
                Total = f.Total,
                Estado = f.Estado
            })
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("preparar/{ordenId:int}")]
    public async Task<ActionResult<FacturaPreviaOrdenDto>> PrepararDesdeOrden(int ordenId, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Include(o => o.Vehiculo)
                .ThenInclude(v => v.Cliente)
            .Include(o => o.OrdenServicios)
                .ThenInclude(os => os.Servicio)
            .FirstOrDefaultAsync(o => o.OrdenId == ordenId, ct);

        if (orden is null)
            return NotFound();

        var facturaExistenteId = await db.Facturas
            .AsNoTracking()
            .Where(f => f.OrdenId == ordenId && f.Estado == Factura.EstadoEmitida)
            .Select(f => (int?)f.FacturaId)
            .FirstOrDefaultAsync(ct);

        List<DetalleFacturaCreateItemDto> lineasSugeridas;
        if (orden.OrdenServicios.Count > 0)
        {
            lineasSugeridas = orden.OrdenServicios
                .OrderBy(os => os.OrdenServicioId)
                .Select(os =>
                {
                    var desc = string.IsNullOrWhiteSpace(os.Detalle)
                        ? os.Servicio.Nombre
                        : $"{os.Servicio.Nombre} — {os.Detalle}";
                    if (desc.Length > 250)
                        desc = desc[..250];

                    return new DetalleFacturaCreateItemDto
                    {
                        Descripcion = desc,
                        Cantidad = 1m,
                        PrecioUnitario = os.CostoEstimado,
                        Descuento = 0m,
                        PorcentajeImpuesto = 15m
                    };
                })
                .ToList();
        }
        else
        {
            lineasSugeridas =
            [
                new DetalleFacturaCreateItemDto
                {
                    Descripcion = orden.Servicio,
                    Cantidad = 1m,
                    PrecioUnitario = orden.Costo,
                    Descuento = 0m,
                    PorcentajeImpuesto = 15m
                }
            ];
        }

        var caisActivos = await db.CAIs
            .AsNoTracking()
            .Where(c => c.Estado == CAI.EstadoActivo)
            .Select(c => new
            {
                Entidad = c,
                FacturasCount = c.Facturas.Count
            })
            .ToListAsync(ct);

        var hoy = DateTime.Today;
        var caisVigentes = caisActivos
            .Select(x => CaiNumeracionHelper.MapearResumen(x.Entidad, x.FacturasCount, hoy))
            .Where(x => x.VigenteParaEmision)
            .OrderBy(x => x.FechaLimiteEmision)
            .ToList();

        return Ok(new FacturaPreviaOrdenDto
        {
            OrdenId = orden.OrdenId,
            OrdenResumen = $"Orden #{orden.OrdenId} · {orden.Vehiculo.Placa} — {orden.Servicio}",
            EstadoOrden = orden.Estado,
            ClienteId = orden.Vehiculo.ClienteId,
            NombreCliente = orden.Vehiculo.Cliente.Nombre,
            VehiculoPlaca = orden.Vehiculo.Placa,
            VehiculoDescripcion = $"{orden.Vehiculo.Marca} {orden.Vehiculo.Modelo} ({orden.Vehiculo.Anio})",
            FacturaExistenteId = facturaExistenteId,
            CaisVigentes = caisVigentes,
            LineasSugeridas = lineasSugeridas
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FacturaDetalleDto>> ObtenerPorId(int id, CancellationToken ct)
    {
        var detalle = await ObtenerDetalleInterno(id, ct);
        return detalle is null ? NotFound() : Ok(detalle);
    }

    [HttpPost]
    public async Task<ActionResult<FacturaDetalleDto>> Emitir(FacturaCreateDto input, CancellationToken ct)
    {
        if (input.Detalles is null || input.Detalles.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "La factura debe incluir al menos un servicio o concepto en el detalle.");
            return ValidationProblem(ModelState);
        }

        var strategy = db.Database.CreateExecutionStrategy();
        var facturaIdCreada = await strategy.ExecuteAsync<int?>(async () =>
        {
            db.ChangeTracker.Clear();
            ModelState.Clear();

            await using var transaccion = await db.Database.BeginTransactionAsync(ct);

            var orden = await db.OrdenesTrabajo
                .Include(o => o.Vehiculo)
                .FirstOrDefaultAsync(o => o.OrdenId == input.OrdenId, ct);

            if (orden is null)
            {
                ModelState.AddModelError(nameof(input.OrdenId), "La orden de trabajo seleccionada no existe.");
                return null;
            }

            if (!string.Equals(orden.Estado, OrdenTrabajo.EstadoFinalizada, StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    nameof(input.OrdenId),
                    "Solo se pueden generar facturas para órdenes de trabajo en estado Finalizada.");
                return null;
            }

            if (await db.Facturas.AnyAsync(f => f.OrdenId == orden.OrdenId && f.Estado == Factura.EstadoEmitida, ct))
            {
                ModelState.AddModelError(
                    nameof(input.OrdenId),
                    "Esta orden de trabajo ya tiene una factura emitida activa.");
                return null;
            }

            var cai = await db.CAIs.FirstOrDefaultAsync(c => c.CAIId == input.CAIId, ct);
            if (cai is null)
            {
                ModelState.AddModelError(nameof(input.CAIId), "Selecciona una autorización CAI existente.");
                return null;
            }

            if (!string.Equals(cai.Estado, CAI.EstadoActivo, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(input.CAIId), "La autorización CAI seleccionada no se encuentra en estado Activo.");
                return null;
            }

            if (cai.FechaLimiteEmision.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(input.CAIId), "La fecha límite de emisión del CAI seleccionado ya venció.");
                return null;
            }

            if (!CaiNumeracionHelper.IntentarLeerRangos(cai, out var rangoInicial, out var rangoFinal, out var correlativoActual, out var ancho) ||
                correlativoActual < rangoInicial ||
                correlativoActual > rangoFinal)
            {
                ModelState.AddModelError(
                    nameof(input.CAIId),
                    "El correlativo actual del CAI está fuera del rango autorizado o se ha agotado.");
                return null;
            }

            var prefijo = CaiNumeracionHelper.ConstruirPrefijo(cai);
            var numeroFactura = $"{prefijo}-{correlativoActual.ToString().PadLeft(ancho, '0')}";

            if (await db.Facturas.AnyAsync(f => f.NumeroFactura == numeroFactura, ct))
            {
                ModelState.AddModelError(
                    nameof(input.CAIId),
                    $"El número correlativo {numeroFactura} ya fue utilizado en otro comprobante.");
                return null;
            }

            decimal subtotalFactura = 0m;
            decimal descuentoTotal = 0m;
            decimal impuestoTotal = 0m;
            var renglones = new List<DetalleFactura>(input.Detalles.Count);

            for (var idx = 0; idx < input.Detalles.Count; idx++)
            {
                var item = input.Detalles[idx];
                if (string.IsNullOrWhiteSpace(item.Descripcion))
                {
                    ModelState.AddModelError($"Detalles[{idx}].Descripcion", "Ingresa la descripción del servicio.");
                    continue;
                }

                var cantidad = Math.Round(item.Cantidad, 2, MidpointRounding.AwayFromZero);
                var precio = Math.Round(item.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
                var descuento = Math.Round(item.Descuento, 2, MidpointRounding.AwayFromZero);
                var tasaImpuesto = Math.Round(item.PorcentajeImpuesto, 2, MidpointRounding.AwayFromZero);

                if (cantidad <= 0m || precio < 0m || descuento < 0m)
                {
                    ModelState.AddModelError(string.Empty, "Revisa que las cantidades sean mayores a cero y los importes no sean negativos.");
                    continue;
                }

                var brutoLinea = Math.Round(cantidad * precio, 2, MidpointRounding.AwayFromZero);
                if (descuento > brutoLinea)
                {
                    ModelState.AddModelError(
                        $"Detalles[{idx}].Descuento",
                        $"El descuento en la línea #{idx + 1} no puede superar el importe bruto (L {brutoLinea:N2}).");
                    continue;
                }

                var baseGravable = brutoLinea - descuento;
                var impuestoLinea = Math.Round(baseGravable * (tasaImpuesto / 100m), 2, MidpointRounding.AwayFromZero);
                var subtotalLinea = baseGravable + impuestoLinea;

                subtotalFactura += brutoLinea;
                descuentoTotal += descuento;
                impuestoTotal += impuestoLinea;

                renglones.Add(new DetalleFactura
                {
                    Descripcion = item.Descripcion.Trim(),
                    Cantidad = cantidad,
                    PrecioUnitario = precio,
                    Descuento = descuento,
                    Impuesto = impuestoLinea,
                    SubtotalLinea = subtotalLinea
                });
            }

            if (!ModelState.IsValid)
                return null;

            var totalFactura = subtotalFactura - descuentoTotal + impuestoTotal;

            var factura = new Factura
            {
                OrdenId = orden.OrdenId,
                ClienteId = orden.Vehiculo.ClienteId,
                CAIId = cai.CAIId,
                NumeroFactura = numeroFactura,
                FechaEmision = DateTime.Now,
                RTNCliente = string.IsNullOrWhiteSpace(input.RTNCliente) ? null : input.RTNCliente.Trim(),
                NombreCliente = input.NombreCliente.Trim(),
                DireccionCliente = string.IsNullOrWhiteSpace(input.DireccionCliente) ? null : input.DireccionCliente.Trim(),
                Subtotal = subtotalFactura,
                DescuentoTotal = descuentoTotal,
                ImpuestoTotal = impuestoTotal,
                Total = totalFactura,
                Estado = Factura.EstadoEmitida,
                Detalles = renglones
            };

            db.Facturas.Add(factura);

            var siguienteCorrelativo = correlativoActual + 1;
            cai.CorrelativoActual = siguienteCorrelativo.ToString().PadLeft(ancho, '0');
            if (siguienteCorrelativo > rangoFinal)
            {
                cai.Estado = CAI.EstadoAgotado;
            }

            try
            {
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "El número de factura generado ya existe. Intenta emitir de nuevo.");
                return null;
            }

            return factura.FacturaId;
        });

        if (!facturaIdCreada.HasValue)
            return ValidationProblem(ModelState);

        var creada = await ObtenerDetalleInterno(facturaIdCreada.Value, ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = facturaIdCreada.Value }, creada!);
    }

    [HttpPost("{id:int}/anular")]
    public async Task<ActionResult<FacturaDetalleDto>> Anular(int id, CancellationToken ct)
    {
        var factura = await db.Facturas.FindAsync([id], ct);
        if (factura is null)
            return NotFound();

        if (!string.Equals(factura.Estado, Factura.EstadoAnulada, StringComparison.Ordinal))
        {
            factura.Estado = Factura.EstadoAnulada;
            await db.SaveChangesAsync(ct);
        }

        var detalle = await ObtenerDetalleInterno(id, ct);
        return Ok(detalle!);
    }

    private async Task<FacturaDetalleDto?> ObtenerDetalleInterno(int id, CancellationToken ct)
    {
        var factura = await db.Facturas
            .AsNoTracking()
            .Include(f => f.AutorizacionCAI)
            .Include(f => f.Cliente)
            .Include(f => f.OrdenTrabajo)
                .ThenInclude(o => o.Vehiculo)
            .Include(f => f.OrdenTrabajo)
                .ThenInclude(o => o.Mecanico)
            .Include(f => f.Detalles)
            .FirstOrDefaultAsync(f => f.FacturaId == id, ct);

        if (factura is null)
            return null;

        return new FacturaDetalleDto
        {
            FacturaId = factura.FacturaId,
            NumeroFactura = factura.NumeroFactura,
            FechaEmision = factura.FechaEmision,
            Estado = factura.Estado,
            OrdenId = factura.OrdenId,
            OrdenServicioResumen = factura.OrdenTrabajo.Servicio,
            VehiculoPlaca = factura.OrdenTrabajo.Vehiculo.Placa,
            VehiculoDescripcion = $"{factura.OrdenTrabajo.Vehiculo.Marca} {factura.OrdenTrabajo.Vehiculo.Modelo} ({factura.OrdenTrabajo.Vehiculo.Anio})",
            MecanicoNombre = factura.OrdenTrabajo.Mecanico.Nombre,
            ClienteId = factura.ClienteId,
            NombreCliente = factura.NombreCliente,
            RTNCliente = factura.RTNCliente,
            DireccionCliente = factura.DireccionCliente,
            TelefonoCliente = factura.Cliente.Telefono,
            CAIId = factura.CAIId,
            CodigoCAI = factura.AutorizacionCAI.CodigoCAI,
            RangoAutorizadoTexto = CaiNumeracionHelper.FormatearRangoAutorizado(factura.AutorizacionCAI),
            FechaLimiteEmisionCAI = factura.AutorizacionCAI.FechaLimiteEmision,
            Subtotal = factura.Subtotal,
            DescuentoTotal = factura.DescuentoTotal,
            ImpuestoTotal = factura.ImpuestoTotal,
            Total = factura.Total,
            Detalles = factura.Detalles
                .OrderBy(d => d.DetalleFacturaId)
                .Select(d => new DetalleFacturaItemDto
                {
                    DetalleFacturaId = d.DetalleFacturaId,
                    Descripcion = d.Descripcion,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Descuento = d.Descuento,
                    Impuesto = d.Impuesto,
                    SubtotalLinea = d.SubtotalLinea
                })
                .ToList()
        };
    }
}

