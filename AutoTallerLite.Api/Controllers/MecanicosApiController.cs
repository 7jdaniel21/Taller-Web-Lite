using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/mecanicos")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class MecanicosApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Mecanico>>> Listar()
    {
        var registros = await db.Mecanicos
            .AsNoTracking()
            .OrderBy(r => r.Nombre)
            .ToListAsync();

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Mecanico>> ObtenerPorId(int id)
    {
        var registro = await db.Mecanicos.AsNoTracking().FirstOrDefaultAsync(m => m.MecanicoId == id);
        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<Mecanico>> Crear(MecanicoUpsertDto input)
    {
        var entidad = new Mecanico
        {
            Nombre = input.Nombre.Trim(),
            Telefono = input.Telefono.Trim()
        };

        db.Mecanicos.Add(entidad);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.MecanicoId }, entidad);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Mecanico>> Editar(int id, MecanicoUpsertDto input)
    {
        var registro = await db.Mecanicos.FindAsync(id);
        if (registro is null)
            return NotFound();

        registro.Nombre = input.Nombre.Trim();
        registro.Telefono = input.Telefono.Trim();

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        return Ok(registro);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var registro = await db.Mecanicos.FindAsync(id);
        if (registro is null)
            return NotFound();

        db.Mecanicos.Remove(registro);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar un mecánico con órdenes de trabajo asociadas.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }
}

