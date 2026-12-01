using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/inspecciones")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class InspeccionesApiController(ApplicationDbContext db) : ControllerBase
{

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Inspeccion>>> Listar(
        [FromQuery] string? busqueda,
        CancellationToken ct)
    {
        var consulta = db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim();

            if (int.TryParse(texto.TrimStart('#'), out int numero))
            {
                consulta = consulta.Where(i =>
                    i.OrdenId == numero ||
                    i.Kilometraje == numero ||
                    i.CondicionGeneral.Contains(texto));
            }
            else if (DateTime.TryParse(texto, out DateTime fecha))
            {
                consulta = consulta.Where(i =>
                    i.Fecha.Date == fecha.Date ||
                    i.CondicionGeneral.Contains(texto));
            }
            else
            {
                consulta = consulta.Where(i =>
                    i.CondicionGeneral.Contains(texto));
            }
        }

        var registros = await consulta
            .OrderByDescending(i => i.Fecha)
            .ToListAsync(ct);

        return Ok(registros);
    }


    [HttpGet("{id:int}")]
    public async Task<ActionResult<Inspeccion>> ObtenerPorId(int id)
    {
        var registro = await db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .Include(i => i.Evidencias)
            .FirstOrDefaultAsync(i => i.InspeccionId == id);

        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<Inspeccion>> Crear(InspeccionCreateDto input)
    {
        var ordenExiste = await db.OrdenesTrabajo.AnyAsync(o => o.OrdenId == input.OrdenId);
        if (!ordenExiste)
        {
            ModelState.AddModelError(nameof(input.OrdenId), "Debe seleccionar una orden de trabajo válida.");
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(input.CondicionGeneral))
        {
            ModelState.AddModelError(nameof(input.CondicionGeneral), "Debe ingresar la condición general del vehículo.");
            return ValidationProblem(ModelState);
        }

        var entidad = new Inspeccion
        {
            OrdenId = input.OrdenId,
            Kilometraje = input.Kilometraje,
            CondicionGeneral = input.CondicionGeneral.Trim(),
            Fecha = DateTime.Now
        };

        db.Inspecciones.Add(entidad);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.InspeccionId }, entidad);
    }
}

