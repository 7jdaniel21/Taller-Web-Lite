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
[Route("api/portal/mecanico")]
[Authorize(Roles = Usuario.RolMecanico)]
public sealed class PortalMecanicoApiController(
    ApplicationDbContext db,
    OrdenSeguimientoBuilder seguimientoBuilder) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<PortalMecanicoResumenDto>> ObtenerResumen(
        [FromQuery] string? estado = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var mecanicoId = await ResolverMecanicoIdAsync(ct);
        if (!mecanicoId.HasValue)
        {
            return Problem(
                title: "Tu cuenta de mecánico aún no está vinculada a un perfil de mecánico del taller.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        var mecanico = await db.Mecanicos
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MecanicoId == mecanicoId.Value, ct);
        if (mecanico is null)
            return NotFound();

        var baseQuery = db.OrdenesTrabajo
            .AsNoTracking()
            .Where(o => o.MecanicoId == mecanicoId.Value);

        var totalAsignadas = await baseQuery.CountAsync(ct);
        var pendientes = await baseQuery.CountAsync(o => o.Estado == OrdenTrabajo.EstadoPendiente, ct);
        var enProceso = await baseQuery.CountAsync(o => o.Estado == OrdenTrabajo.EstadoEnProceso, ct);
        var finalizadas = await baseQuery.CountAsync(o => o.Estado == OrdenTrabajo.EstadoFinalizada, ct);

        var usuarioId = ObtenerClaimInt(ClaimTypes.NameIdentifier);
        var totalEvidenciasSubidas = usuarioId.HasValue
            ? await db.EvidenciasInspeccion.CountAsync(e => e.SubidoPorUsuarioId == usuarioId.Value, ct)
            : 0;

        var consulta = baseQuery;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            var est = estado.Trim();
            consulta = consulta.Where(o => o.Estado == est);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            var tPlaca = termino.ToUpperInvariant();
            var limpio = termino.TrimStart('#');
            var esNumero = int.TryParse(limpio, out var numero);

            consulta = consulta.Where(o =>
                (esNumero && o.OrdenId == numero) ||
                o.Servicio.Contains(t) ||
                o.Vehiculo.Placa.Contains(tPlaca) ||
                o.Vehiculo.Marca.Contains(t) ||
                o.Vehiculo.Modelo.Contains(t) ||
                o.Vehiculo.Cliente.Nombre.Contains(t));
        }

        var filas = await consulta
            .OrderByDescending(o => o.Estado == OrdenTrabajo.EstadoEnProceso)
            .ThenByDescending(o => o.Estado == OrdenTrabajo.EstadoPendiente)
            .ThenByDescending(o => o.Fecha)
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

        var ordenes = filas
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

        return Ok(new PortalMecanicoResumenDto
        {
            MecanicoId = mecanico.MecanicoId,
            MecanicoNombre = mecanico.Nombre,
            MecanicoTelefono = mecanico.Telefono,
            TotalAsignadas = totalAsignadas,
            Pendientes = pendientes,
            EnProceso = enProceso,
            Finalizadas = finalizadas,
            TotalEvidenciasSubidas = totalEvidenciasSubidas,
            Ordenes = ordenes
        });
    }

    [HttpGet("ordenes/{id:int}")]
    public async Task<ActionResult<OrdenDetalleDto>> ObtenerOrden(int id, CancellationToken ct = default)
    {
        var mecanicoId = await ResolverMecanicoIdAsync(ct);
        if (!mecanicoId.HasValue)
            return Forbid();

        var detalle = await seguimientoBuilder.ConstruirDetalleOrdenAsync(id, ct);
        if (detalle is null)
            return NotFound();

        if (detalle.Orden.MecanicoId != mecanicoId.Value)
            return Forbid();

        return Ok(detalle);
    }

    [HttpPost("ordenes/{id:int}/estado")]
    public async Task<ActionResult<OrdenDetalleDto>> CambiarEstado(
        int id,
        CambiarEstadoOrdenDto input,
        CancellationToken ct = default)
    {
        var mecanicoId = await ResolverMecanicoIdAsync(ct);
        if (!mecanicoId.HasValue)
            return Forbid();

        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        if (orden.MecanicoId != mecanicoId.Value)
            return Forbid();

        var estadoNuevo = input.EstadoNuevo.Trim();
        if (!OrdenTrabajo.EstadosPermitidos.Contains(estadoNuevo))
        {
            ModelState.AddModelError(nameof(input.EstadoNuevo), "Selecciona un estado válido (Pendiente, En proceso o Finalizada).");
            return ValidationProblem(ModelState);
        }

        var tieneFacturaEmitida = await db.Facturas.AnyAsync(
            f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida, ct);

        if (tieneFacturaEmitida && !string.Equals(estadoNuevo, OrdenTrabajo.EstadoFinalizada, StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                nameof(input.EstadoNuevo),
                "No se puede cambiar el estado de una orden que ya tiene una factura emitida activa.");
            return ValidationProblem(ModelState);
        }

        if (!string.Equals(orden.Estado, estadoNuevo, StringComparison.Ordinal))
        {
            var estadoAnterior = orden.Estado;
            orden.Estado = estadoNuevo;
            db.HistorialEstados.Add(new HistorialEstado
            {
                OrdenId = id,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                FechaCambio = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(input.Observacion)
                    ? $"Actualizado por el mecánico ({User.Identity?.Name})."
                    : input.Observacion.Trim()
            });
            await db.SaveChangesAsync(ct);
        }

        var detalle = await seguimientoBuilder.ConstruirDetalleOrdenAsync(id, ct);
        return Ok(detalle);
    }

    [HttpPost("ordenes/{id:int}/observaciones")]
    public async Task<ActionResult<ObservacionOrden>> AgregarObservacion(
        int id,
        ObservacionCreateDto input,
        CancellationToken ct = default)
    {
        var mecanicoId = await ResolverMecanicoIdAsync(ct);
        if (!mecanicoId.HasValue)
            return Forbid();

        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrdenId == id, ct);

        if (orden is null)
            return NotFound();

        if (orden.MecanicoId != mecanicoId.Value)
            return Forbid();

        if (string.IsNullOrWhiteSpace(input.Descripcion))
        {
            ModelState.AddModelError(nameof(input.Descripcion), "Debe ingresar una observación técnica.");
            return ValidationProblem(ModelState);
        }

        var entidad = new ObservacionOrden
        {
            OrdenId = id,
            Descripcion = input.Descripcion.Trim(),
            Fecha = DateTime.Now
        };

        db.ObservacionesOrden.Add(entidad);
        await db.SaveChangesAsync(ct);

        return Ok(entidad);
    }

    [HttpPost("ordenes/{id:int}/inspecciones")]
    public async Task<ActionResult<Inspeccion>> RegistrarInspeccion(
        int id,
        InspeccionCreateDto input,
        CancellationToken ct = default)
    {
        var mecanicoId = await ResolverMecanicoIdAsync(ct);
        if (!mecanicoId.HasValue)
            return Forbid();

        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrdenId == id, ct);

        if (orden is null)
            return NotFound();

        if (orden.MecanicoId != mecanicoId.Value)
            return Forbid();

        if (string.IsNullOrWhiteSpace(input.CondicionGeneral))
        {
            ModelState.AddModelError(nameof(input.CondicionGeneral), "Debe ingresar la condición general del vehículo.");
            return ValidationProblem(ModelState);
        }

        var entidad = new Inspeccion
        {
            OrdenId = id,
            Kilometraje = input.Kilometraje,
            CondicionGeneral = input.CondicionGeneral.Trim(),
            Fecha = DateTime.Now
        };

        db.Inspecciones.Add(entidad);
        await db.SaveChangesAsync(ct);

        return Ok(entidad);
    }

    private async Task<int?> ResolverMecanicoIdAsync(CancellationToken ct)
    {
        var claimMecanico = ObtenerClaimInt("mecanico_id");
        if (claimMecanico.HasValue)
            return claimMecanico;

        var usuarioId = ObtenerClaimInt(ClaimTypes.NameIdentifier);
        if (!usuarioId.HasValue)
            return null;

        return await db.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioId == usuarioId.Value)
            .Select(u => u.MecanicoId)
            .FirstOrDefaultAsync(ct);
    }

    private int? ObtenerClaimInt(string tipo)
    {
        var raw = User.FindFirstValue(tipo);
        return int.TryParse(raw, out var valor) ? valor : null;
    }
}

