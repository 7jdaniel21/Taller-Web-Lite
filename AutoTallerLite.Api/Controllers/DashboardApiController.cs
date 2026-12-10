using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class DashboardApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardViewModel>> ObtenerResumen(CancellationToken ct = default)
    {
        var hoy = DateTime.Today;
        var caisActivos = await db.CAIs
            .AsNoTracking()
            .Where(c => c.Estado == CAI.EstadoActivo && c.FechaLimiteEmision >= hoy)
            .ToListAsync(ct);

        var hayCaiVigente = caisActivos.Any(c =>
            CaiNumeracionHelper.MapearResumen(c, 0, hoy).VigenteParaEmision);

        var modelo = new DashboardViewModel
        {
            TotalClientes = await db.Clientes.CountAsync(ct),
            TotalVehiculos = await db.Vehiculos.CountAsync(ct),
            TotalMecanicos = await db.Mecanicos.CountAsync(ct),
            TotalInspecciones = await db.Inspecciones.CountAsync(ct),
            TotalObservaciones = await db.ObservacionesOrden.CountAsync(ct),
            TotalOrdenes = await db.OrdenesTrabajo.CountAsync(ct),
            OrdenesPendientes = await db.OrdenesTrabajo.CountAsync(o => o.Estado == OrdenTrabajo.EstadoPendiente, ct),
            OrdenesEnProceso = await db.OrdenesTrabajo.CountAsync(o => o.Estado == OrdenTrabajo.EstadoEnProceso, ct),
            OrdenesFinalizadas = await db.OrdenesTrabajo.CountAsync(o => o.Estado == OrdenTrabajo.EstadoFinalizada, ct),
            TotalServicios = await db.Servicios.CountAsync(ct),
            TotalFacturasEmitidas = await db.Facturas.CountAsync(f => f.Estado == Factura.EstadoEmitida, ct),
            HayCaiVigente = hayCaiVigente,
            UltimasInspecciones = await db.Inspecciones
                .AsNoTracking()
                .OrderByDescending(i => i.Fecha)
                .Take(5)
                .ToListAsync(ct)
        };

        return Ok(modelo);
    }
}
