using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/ordenes")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class OrdenesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<IReadOnlyList<OrdenResumenDto>>> ListarResumen()
    {
        var ordenes = await db.OrdenesTrabajo
            .AsNoTracking()
            .OrderByDescending(o => o.OrdenId)
            .Select(o => new OrdenResumenDto
            {
                OrdenId = o.OrdenId,
                Descripcion = "Orden #" + o.OrdenId + " - " + o.Servicio
            })
            .ToListAsync();

        return Ok(ordenes);
    }
}

