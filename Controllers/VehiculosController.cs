using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class VehiculosController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vehiculos = await db.Vehiculos.AsNoTracking().Include(v => v.Cliente)
            .OrderBy(v => v.Placa).ToListAsync();
        return View(vehiculos);
    }

    [HttpGet]
    public Task<IActionResult> Crear() => MostrarFormulario("Crear", new VehiculoInput());

    [HttpPost]
    public async Task<IActionResult> Crear(VehiculoInput input)
    {
        if (!await ValidarVehiculo(input))
            return await MostrarFormulario("Crear", input);

        var vehiculo = new Vehiculo();
        AplicarDatos(vehiculo, input);
        db.Vehiculos.Add(vehiculo);

        if (!await GuardarVehiculo())
            return await MostrarFormulario("Crear", input);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var vehiculo = await db.Vehiculos.FindAsync(id);
        if (vehiculo is null)
            return NotFound();

        return await MostrarFormulario("Editar", new VehiculoInput
        {
            ClienteId = vehiculo.ClienteId,
            Placa = vehiculo.Placa,
            Marca = vehiculo.Marca,
            Modelo = vehiculo.Modelo,
            Anio = vehiculo.Anio
        }, id);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, VehiculoInput input)
    {
        var vehiculo = await db.Vehiculos.FindAsync(id);
        if (vehiculo is null)
            return NotFound();

        if (!await ValidarVehiculo(input, id))
            return await MostrarFormulario("Editar", input, id);

        AplicarDatos(vehiculo, input);
        try
        {
            if (!await GuardarVehiculo())
                return await MostrarFormulario("Editar", input, id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var vehiculo = await db.Vehiculos.AsNoTracking().Include(v => v.Cliente)
            .SingleOrDefaultAsync(v => v.VehiculoId == id);
        if (vehiculo is null)
            return NotFound();

        return View(vehiculo);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id)
    {
        var vehiculo = await db.Vehiculos.Include(v => v.Cliente)
            .SingleOrDefaultAsync(v => v.VehiculoId == id);
        if (vehiculo is null)
            return NotFound();

        db.Vehiculos.Remove(vehiculo);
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
            ModelState.AddModelError(string.Empty, "No se puede eliminar un vehículo con órdenes de trabajo asociadas.");
            return View(nameof(Eliminar), vehiculo);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> MostrarFormulario(string accion, VehiculoInput input, int? id = null)
    {
        var clientes = await db.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Clientes = new SelectList(clientes, nameof(Cliente.ClienteId), nameof(Cliente.Nombre));
        ViewData["VehiculoId"] = id;
        ViewData["Accion"] = accion;
        return View("Formulario", input);
    }

    private async Task<bool> ValidarVehiculo(VehiculoInput input, int? id = null)
    {
        if (!ModelState.IsValid)
            return false;

        if (!await db.Clientes.AnyAsync(c => c.ClienteId == input.ClienteId))
            ModelState.AddModelError(nameof(input.ClienteId), "Selecciona un cliente existente.");

        var placa = input.Placa.Trim().ToUpperInvariant();
        if (await db.Vehiculos.AnyAsync(v => v.Placa == placa && v.VehiculoId != id))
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

    private async Task<bool> GuardarVehiculo()
    {
        try
        {
            await db.SaveChangesAsync();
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
