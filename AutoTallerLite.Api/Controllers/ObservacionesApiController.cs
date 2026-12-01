using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/observaciones")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ObservacionesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ObservacionOrden>>> Listar()
    {
        var registros = await db.ObservacionesOrden
            .AsNoTracking()
            .OrderByDescending(o => o.Fecha)
            .ToListAsync();

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ObservacionOrden>> ObtenerPorId(int id)
    {
        var registro = await db.ObservacionesOrden
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.ObservacionId == id);

        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<ObservacionOrden>> Crear(ObservacionCreateDto input)
    {
        var existeOrden = await db.OrdenesTrabajo.AnyAsync(o => o.OrdenId == input.OrdenId);
        if (!existeOrden)
        {
            ModelState.AddModelError(nameof(input.OrdenId), "Debe seleccionar una orden de trabajo válida.");
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(input.Descripcion))
        {
            ModelState.AddModelError(nameof(input.Descripcion), "Debe ingresar una observación.");
            return ValidationProblem(ModelState);
        }

        var entidad = new ObservacionOrden
        {
            OrdenId = input.OrdenId,
            Descripcion = input.Descripcion.Trim(),
            Fecha = DateTime.Now
        };

        db.ObservacionesOrden.Add(entidad);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.ObservacionId }, entidad);
    }
}

