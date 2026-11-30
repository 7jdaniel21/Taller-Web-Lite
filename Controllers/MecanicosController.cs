using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class MecanicosController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var registros = await db.Mecanicos.AsNoTracking().OrderBy(r => r.Nombre).ToListAsync();
        return View(registros);
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Mecanico());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("Nombre,Telefono")] Mecanico input)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        db.Mecanicos.Add(input);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var registro = await db.Mecanicos.FindAsync(id);
        if (registro is null)
            return NotFound();

        return Formulario("Editar", registro);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, [Bind("Nombre,Telefono")] Mecanico input)
    {
        var registro = await db.Mecanicos.FindAsync(id);
        if (registro is null)
            return NotFound();

        input.MecanicoId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        registro.Nombre = input.Nombre;
        registro.Telefono = input.Telefono;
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
        var registro = await db.Mecanicos.FindAsync(id);
        if (registro is null)
            return NotFound();

        return View(registro);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id)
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
            return View(nameof(Eliminar), registro);
        }

        return RedirectToAction(nameof(Index));
    }

    private IActionResult Formulario(string accion, Mecanico registro)
    {
        ViewData["Accion"] = accion;
        return View("Formulario", registro);
    }
}
