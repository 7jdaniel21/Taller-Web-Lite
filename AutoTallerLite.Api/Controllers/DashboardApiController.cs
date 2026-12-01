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
    public async Task<ActionResult<DashboardViewModel>> ObtenerResumen()
    {
        var modelo = new DashboardViewModel
        {
            TotalClientes = await db.Clientes.CountAsync(),
            TotalVehiculos = await db.Vehiculos.CountAsync(),
            TotalMecanicos = await db.Mecanicos.CountAsync(),
            TotalInspecciones = await db.Inspecciones.CountAsync(),
            TotalObservaciones = await db.ObservacionesOrden.CountAsync(),
            UltimasInspecciones = await db.Inspecciones
                .AsNoTracking()
                .OrderByDescending(i => i.Fecha)
                .Take(5)
                .ToListAsync()
        };

        return Ok(modelo);
    }
}

