using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ClientesController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var registros = await db.Clientes.AsNoTracking().OrderBy(r => r.Nombre).ToListAsync();
        return View(registros);
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Cliente());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("Nombre,Telefono,Correo")] Cliente input)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        db.Clientes.Add(input);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var registro = await db.Clientes.FindAsync(id);
        if (registro is null)
            return NotFound();

        return Formulario("Editar", registro);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, [Bind("Nombre,Telefono,Correo")] Cliente input)
    {
        var registro = await db.Clientes.FindAsync(id);
        if (registro is null)
            return NotFound();

        input.ClienteId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        registro.Nombre = input.Nombre;
        registro.Telefono = input.Telefono;
        registro.Correo = input.Correo;
        try
        {
            await db.SaveChangesAsync();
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
        var registro = await db.Clientes.FindAsync(id);
        if (registro is null)
            return NotFound();

        return View(registro);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id)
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
            return View(nameof(Eliminar), registro);
        }

        return RedirectToAction(nameof(Index));
    }

    private IActionResult Formulario(string accion, Cliente registro)
    {
        ViewData["Accion"] = accion;
        return View("Formulario", registro);
    }
}
