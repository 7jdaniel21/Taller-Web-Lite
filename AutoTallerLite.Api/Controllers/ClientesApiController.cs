using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/clientes")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ClientesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Cliente>>> Listar()
    {
        var registros = await db.Clientes
            .AsNoTracking()
            .OrderBy(r => r.Nombre)
            .ToListAsync();

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Cliente>> ObtenerPorId(int id)
    {
        var registro = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.ClienteId == id);
        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<Cliente>> Crear(ClienteUpsertDto input)
    {
        var entidad = new Cliente
        {
            Nombre = input.Nombre.Trim(),
            Telefono = input.Telefono.Trim(),
            Correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim()
        };

        db.Clientes.Add(entidad);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.ClienteId }, entidad);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Cliente>> Editar(int id, ClienteUpsertDto input)
    {
        var registro = await db.Clientes.FindAsync(id);
        if (registro is null)
            return NotFound();

        registro.Nombre = input.Nombre.Trim();
        registro.Telefono = input.Telefono.Trim();
        registro.Correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim();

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
        var registro = await db.Clientes.FindAsync(id);
        if (registro is null)
            return NotFound();

        db.Clientes.Remove(registro);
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
            ModelState.AddModelError(string.Empty, "No se puede eliminar un cliente con vehículos o facturas asociados.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }
}

