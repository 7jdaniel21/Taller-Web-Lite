using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/servicios")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ServiciosApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Servicio>>> Listar(
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.Servicios.AsNoTracking().AsQueryable();

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            var limpio = termino.TrimStart('L', 'l').Replace(",", string.Empty).Trim();
            consulta = limpio.Length > 0
                ? consulta.Where(s =>
                    s.Nombre.Contains(t) ||
                    (s.Descripcion != null && s.Descripcion.Contains(t)) ||
                    s.PrecioReferencia.ToString().Contains(limpio))
                : consulta.Where(s =>
                    s.Nombre.Contains(t) ||
                    (s.Descripcion != null && s.Descripcion.Contains(t)));
        }

        var registros = await consulta
            .OrderBy(s => s.Nombre)
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Servicio>> ObtenerPorId(int id, CancellationToken ct)
    {
        var registro = await db.Servicios
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ServicioId == id, ct);

        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<Servicio>> Crear(ServicioUpsertDto input, CancellationToken ct)
    {
        var entidad = new Servicio
        {
            Nombre = input.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(input.Descripcion) ? null : input.Descripcion.Trim(),
            PrecioReferencia = Math.Round(input.PrecioReferencia, 2, MidpointRounding.AwayFromZero)
        };

        db.Servicios.Add(entidad);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.ServicioId }, entidad);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Servicio>> Editar(int id, ServicioUpsertDto input, CancellationToken ct)
    {
        var registro = await db.Servicios.FindAsync([id], ct);
        if (registro is null)
            return NotFound();

        registro.Nombre = input.Nombre.Trim();
        registro.Descripcion = string.IsNullOrWhiteSpace(input.Descripcion) ? null : input.Descripcion.Trim();
        registro.PrecioReferencia = Math.Round(input.PrecioReferencia, 2, MidpointRounding.AwayFromZero);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        return Ok(registro);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var registro = await db.Servicios.FindAsync([id], ct);
        if (registro is null)
            return NotFound();

        db.Servicios.Remove(registro);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(
                string.Empty,
                "No se puede eliminar un servicio del catálogo que ya está asociado a órdenes de trabajo.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }
}

