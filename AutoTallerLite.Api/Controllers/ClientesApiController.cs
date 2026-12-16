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
    public async Task<ActionResult<IReadOnlyList<Cliente>>> Listar(
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = FiltrarClientes(db.Clientes.AsNoTracking(), q);
        var registros = await consulta
            .OrderBy(r => r.Nombre)
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("resumen")]
    public async Task<ActionResult<IReadOnlyList<ClienteResumenDto>>> ListarResumen(
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = FiltrarClientes(db.Clientes.AsNoTracking(), q);
        var registros = await consulta
            .OrderBy(c => c.Nombre)
            .Select(c => new ClienteResumenDto
            {
                ClienteId = c.ClienteId,
                DNI = c.DNI,
                Nombre = c.Nombre,
                Telefono = c.Telefono,
                Correo = c.Correo,
                Direccion = c.Direccion,
                Ciudad = c.Ciudad,
                CantidadVehiculos = db.Vehiculos.Count(v => v.ClienteId == c.ClienteId)
            })
            .ToListAsync(ct);

        return Ok(registros);
    }

    private static IQueryable<Cliente> FiltrarClientes(IQueryable<Cliente> consulta, string? q)
    {
        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            consulta = consulta.Where(c =>
                c.DNI.Contains(t) ||
                c.Nombre.Contains(t) ||
                c.Telefono.Contains(t) ||
                (c.Correo != null && c.Correo.Contains(t)) ||
                (c.Direccion != null && c.Direccion.Contains(t)) ||
                (c.Ciudad != null && c.Ciudad.Contains(t)));
        }

        return consulta;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Cliente>> ObtenerPorId(int id, CancellationToken ct)
    {
        var registro = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.ClienteId == id, ct);
        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpGet("{id:int}/detalle")]
    public async Task<ActionResult<ClienteDetalleDto>> ObtenerDetalle(int id, CancellationToken ct)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.ClienteId == id, ct);
        if (cliente is null)
            return NotFound();

        var vehiculos = await db.Vehiculos
            .AsNoTracking()
            .Where(v => v.ClienteId == id)
            .OrderBy(v => v.Placa)
            .ToListAsync(ct);

        return Ok(new ClienteDetalleDto
        {
            Cliente = cliente,
            Vehiculos = vehiculos
        });
    }

    [HttpPost]
    public async Task<ActionResult<Cliente>> Crear(ClienteUpsertDto input, CancellationToken ct)
    {
        var dniLimpio = input.DNI.Trim();
        if (await db.Clientes.AnyAsync(c => c.DNI == dniLimpio, ct))
        {
            ModelState.AddModelError(nameof(input.DNI), "Ya existe un cliente registrado con este DNI.");
            return ValidationProblem(ModelState);
        }

        var entidad = new Cliente
        {
            DNI = dniLimpio,
            Nombre = input.Nombre.Trim(),
            Telefono = input.Telefono.Trim(),
            Correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim(),
            Direccion = input.Direccion!.Trim(),
            Ciudad = string.IsNullOrWhiteSpace(input.Ciudad) ? null : input.Ciudad.Trim()
        };

        db.Clientes.Add(entidad);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(input.DNI), "Ya existe un cliente registrado con este DNI.");
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.ClienteId }, entidad);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Cliente>> Editar(int id, ClienteUpsertDto input, CancellationToken ct)
    {
        var registro = await db.Clientes.FindAsync([id], ct);
        if (registro is null)
            return NotFound();

        var dniLimpio = input.DNI.Trim();
        if (await db.Clientes.AnyAsync(c => c.DNI == dniLimpio && c.ClienteId != id, ct))
        {
            ModelState.AddModelError(nameof(input.DNI), "Ya existe otro cliente registrado con este DNI.");
            return ValidationProblem(ModelState);
        }

        registro.DNI = dniLimpio;
        registro.Nombre = input.Nombre.Trim();
        registro.Telefono = input.Telefono.Trim();
        registro.Correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim();
        registro.Direccion = input.Direccion!.Trim();
        registro.Ciudad = string.IsNullOrWhiteSpace(input.Ciudad) ? null : input.Ciudad.Trim();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(input.DNI), "Ya existe otro cliente registrado con este DNI.");
            return ValidationProblem(ModelState);
        }

        return Ok(registro);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var registro = await db.Clientes.FindAsync([id], ct);
        if (registro is null)
            return NotFound();

        db.Clientes.Remove(registro);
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
            ModelState.AddModelError(string.Empty, "No se puede eliminar un cliente con vehículos o facturas asociados.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }
}
