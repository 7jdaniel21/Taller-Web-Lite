using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/vehiculos")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class VehiculosApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Vehiculo>>> Listar(
        [FromQuery] int? clienteId = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.Vehiculos
            .AsNoTracking()
            .Include(v => v.Cliente)
            .AsQueryable();

        if (clienteId.HasValue)
        {
            consulta = consulta.Where(v => v.ClienteId == clienteId.Value);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            var tPlaca = termino.ToUpperInvariant();
            consulta = consulta.Where(v =>
                v.Placa.Contains(tPlaca) ||
                v.Marca.Contains(t) ||
                v.Modelo.Contains(t) ||
                v.Cliente.Nombre.Contains(t) ||
                v.Anio.ToString().Contains(t));
        }

        var vehiculos = await consulta
            .OrderBy(v => v.Placa)
            .ToListAsync(ct);

        return Ok(vehiculos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Vehiculo>> ObtenerPorId(int id, CancellationToken ct)
    {
        var vehiculo = await db.Vehiculos
            .AsNoTracking()
            .Include(v => v.Cliente)
            .SingleOrDefaultAsync(v => v.VehiculoId == id, ct);

        return vehiculo is null ? NotFound() : Ok(vehiculo);
    }

    [HttpPost]
    public async Task<ActionResult<Vehiculo>> Crear(VehiculoInput input, CancellationToken ct)
    {
        if (!await ValidarVehiculo(input, null, ct))
            return ValidationProblem(ModelState);

        var vehiculo = new Vehiculo();
        AplicarDatos(vehiculo, input);
        db.Vehiculos.Add(vehiculo);

        if (!await GuardarVehiculo(ct))
            return ValidationProblem(ModelState);

        await db.Entry(vehiculo).Reference(v => v.Cliente).LoadAsync(ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = vehiculo.VehiculoId }, vehiculo);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Vehiculo>> Editar(int id, VehiculoInput input, CancellationToken ct)
    {
        var vehiculo = await db.Vehiculos.FindAsync([id], ct);
        if (vehiculo is null)
            return NotFound();

        if (!await ValidarVehiculo(input, id, ct))
            return ValidationProblem(ModelState);

        AplicarDatos(vehiculo, input);
        try
        {
            if (!await GuardarVehiculo(ct))
                return ValidationProblem(ModelState);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        await db.Entry(vehiculo).Reference(v => v.Cliente).LoadAsync(ct);
        return Ok(vehiculo);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var vehiculo = await db.Vehiculos.FindAsync([id], ct);
        if (vehiculo is null)
            return NotFound();

        db.Vehiculos.Remove(vehiculo);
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
            ModelState.AddModelError(string.Empty, "No se puede eliminar un vehículo con órdenes de trabajo asociadas.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    private async Task<bool> ValidarVehiculo(VehiculoInput input, int? id, CancellationToken ct)
    {
        if (!await db.Clientes.AnyAsync(c => c.ClienteId == input.ClienteId, ct))
            ModelState.AddModelError(nameof(input.ClienteId), "Selecciona un cliente existente.");

        var placa = input.Placa.Trim().ToUpperInvariant();
        if (await db.Vehiculos.AnyAsync(v => v.Placa == placa && v.VehiculoId != id, ct))
            ModelState.AddModelError(nameof(input.Placa), "Esta placa ya está registrada.");

        return ModelState.IsValid;
    }

    private static void AplicarDatos(Vehiculo vehiculo, VehiculoInput input)
    {
        vehiculo.ClienteId = input.ClienteId;
        vehiculo.Placa = input.Placa.Trim().ToUpperInvariant();
        vehiculo.Marca = input.Marca.Trim();
        vehiculo.Modelo = input.Modelo.Trim();
        vehiculo.Anio = input.Anio;
    }

    private async Task<bool> GuardarVehiculo(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(VehiculoInput.Placa), "Esta placa ya está registrada.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(nameof(VehiculoInput.ClienteId), "Selecciona un cliente existente.");
        }

        return false;
    }
}
