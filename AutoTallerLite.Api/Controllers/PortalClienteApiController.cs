using System.Security.Claims;
using AutoTallerLite.Api.Services;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/portal/cliente")]
[Authorize(Roles = Usuario.RolCliente)]
public sealed class PortalClienteApiController(
    ApplicationDbContext db,
    OrdenSeguimientoBuilder seguimientoBuilder) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<PortalClienteResumenDto>> ObtenerResumen(CancellationToken ct = default)
    {
        var clienteId = await ResolverClienteIdAsync(ct);
        if (!clienteId.HasValue)
        {
            return Problem(
                title: "Tu cuenta aún no está vinculada a un expediente de cliente del taller.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        var cliente = await db.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ClienteId == clienteId.Value, ct);
        if (cliente is null)
            return NotFound();

        var vehiculos = await db.Vehiculos
            .AsNoTracking()
            .Where(v => v.ClienteId == clienteId.Value)
            .OrderBy(v => v.Placa)
            .ToListAsync(ct);

        var filasOrdenes = await db.OrdenesTrabajo
            .AsNoTracking()
            .Where(o => o.Vehiculo.ClienteId == clienteId.Value)
            .OrderByDescending(o => o.Fecha)
            .ThenByDescending(o => o.OrdenId)
            .Select(o => new
            {
                o.OrdenId,
                o.Fecha,
                UltimaActualizacion = o.HistorialEstados
                    .OrderByDescending(h => h.FechaCambio)
                    .Select(h => (DateTime?)h.FechaCambio)
                    .FirstOrDefault() ?? o.Fecha,
                o.VehiculoId,
                VehiculoPlaca = o.Vehiculo.Placa,
                VehiculoDescripcion = o.Vehiculo.Marca + " " + o.Vehiculo.Modelo + " (" + o.Vehiculo.Anio + ")",
                ClienteId = o.Vehiculo.ClienteId,
                ClienteNombre = o.Vehiculo.Cliente.Nombre,
                ClienteTelefono = o.Vehiculo.Cliente.Telefono,
                o.MecanicoId,
                MecanicoNombre = o.Mecanico.Nombre,
                o.Servicio,
                o.Costo,
                o.Estado,
                TotalServicios = o.OrdenServicios.Count,
                TotalInspecciones = o.Inspecciones.Count,
                TotalObservaciones = o.ObservacionesOrden.Count,
                TotalEvidencias = db.EvidenciasInspeccion.Count(
                    e => e.OrdenId == o.OrdenId || (e.Inspeccion != null && e.Inspeccion.OrdenId == o.OrdenId)),
                FacturaEmitida = o.Facturas
                    .Where(f => f.Estado == Factura.EstadoEmitida)
                    .Select(f => new { f.FacturaId, f.NumeroFactura })
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        var ordenes = filasOrdenes
            .Select(f => new OrdenPortalResumenDto
            {
                OrdenId = f.OrdenId,
                Fecha = f.Fecha,
                UltimaActualizacion = f.UltimaActualizacion,
                VehiculoId = f.VehiculoId,
                VehiculoPlaca = f.VehiculoPlaca,
                VehiculoDescripcion = f.VehiculoDescripcion,
                ClienteId = f.ClienteId,
                ClienteNombre = f.ClienteNombre,
                ClienteTelefono = f.ClienteTelefono,
                MecanicoId = f.MecanicoId,
                MecanicoNombre = f.MecanicoNombre,
                Servicio = f.Servicio,
                Costo = f.Costo,
                Estado = f.Estado,
                PorcentajeProgreso = OrdenSeguimientoBuilder.CalcularPorcentajeProgreso(f.Estado, f.FacturaEmitida is not null),
                TotalServicios = f.TotalServicios,
                TotalInspecciones = f.TotalInspecciones,
                TotalObservaciones = f.TotalObservaciones,
                TotalEvidencias = f.TotalEvidencias,
                FacturaEmitidaId = f.FacturaEmitida?.FacturaId,
                NumeroFacturaEmitida = f.FacturaEmitida?.NumeroFactura
            })
            .ToList();

        var facturas = await db.Facturas
            .AsNoTracking()
            .Where(f => f.ClienteId == clienteId.Value)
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

        return Ok(new PortalClienteResumenDto
        {
            ClienteId = cliente.ClienteId,
            ClienteNombre = cliente.Nombre,
            ClienteTelefono = cliente.Telefono,
            ClienteCorreo = cliente.Correo,
            TotalVehiculos = vehiculos.Count,
            OrdenesActivas = ordenes.Count(o => o.Estado != OrdenTrabajo.EstadoFinalizada),
            OrdenesFinalizadas = ordenes.Count(o => o.Estado == OrdenTrabajo.EstadoFinalizada),
            TotalFacturas = facturas.Count(f => f.Estado == Factura.EstadoEmitida),
            Vehiculos = vehiculos,
            Ordenes = ordenes,
            Facturas = facturas
        });
    }

    [HttpGet("ordenes/{id:int}")]
    public async Task<ActionResult<OrdenDetalleDto>> ObtenerOrden(int id, CancellationToken ct = default)
    {
        var clienteId = await ResolverClienteIdAsync(ct);
        if (!clienteId.HasValue)
            return Forbid();

        var detalle = await seguimientoBuilder.ConstruirDetalleOrdenAsync(id, ct);
        if (detalle is null)
            return NotFound();

        if (detalle.Orden.ClienteId != clienteId.Value)
            return Forbid();

        return Ok(detalle);
    }

    [HttpGet("facturas/{id:int}")]
    public async Task<ActionResult<FacturaDetalleDto>> ObtenerFactura(int id, CancellationToken ct = default)
    {
        var clienteId = await ResolverClienteIdAsync(ct);
        if (!clienteId.HasValue)
            return Forbid();

        var factura = await db.Facturas
            .AsNoTracking()
            .Include(f => f.Detalles)
            .Include(f => f.AutorizacionCAI)
            .Include(f => f.Cliente)
            .Include(f => f.OrdenTrabajo)
                .ThenInclude(o => o.Vehiculo)
            .Include(f => f.OrdenTrabajo)
                .ThenInclude(o => o.Mecanico)
            .FirstOrDefaultAsync(f => f.FacturaId == id && f.ClienteId == clienteId.Value, ct);

        if (factura is null)
            return NotFound();

        var prefijo = $"{factura.AutorizacionCAI.Establecimiento}-{factura.AutorizacionCAI.PuntoEmision}-{factura.AutorizacionCAI.TipoDocumento}";
        return Ok(new FacturaDetalleDto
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
            RangoAutorizadoTexto = $"{prefijo}-{factura.AutorizacionCAI.RangoInicial} al {prefijo}-{factura.AutorizacionCAI.RangoFinal}",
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
        });
    }

    private async Task<int?> ResolverClienteIdAsync(CancellationToken ct)
    {
        var claimCliente = ObtenerClaimInt("cliente_id");
        if (claimCliente.HasValue)
            return claimCliente;

        var usuarioId = ObtenerClaimInt(ClaimTypes.NameIdentifier);
        if (!usuarioId.HasValue)
            return null;

        return await db.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioId == usuarioId.Value)
            .Select(u => u.ClienteId)
            .FirstOrDefaultAsync(ct);
    }

    private int? ObtenerClaimInt(string tipo)
    {
        var raw = User.FindFirstValue(tipo);
        return int.TryParse(raw, out var valor) ? valor : null;
    }
}

