
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class InspeccionesController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var registros = await db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .OrderByDescending(i => i.Fecha)
            .ToListAsync();

        return View(registros);
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        return await Formulario(new Inspeccion());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("OrdenId,Kilometraje,CondicionGeneral")] Inspeccion input)
    {
        ModelState.Remove(nameof(Inspeccion.OrdenTrabajo));

        var ordenExiste = await db.OrdenesTrabajo
            .AnyAsync(o => o.OrdenId == input.OrdenId);

        if (!ordenExiste)
        {
            ModelState.AddModelError(
                nameof(input.OrdenId),
                "Debe seleccionar una orden de trabajo válida.");
        }

        if (!ModelState.IsValid)
            return await Formulario(input);

        input.Fecha = DateTime.Now;

        db.Inspecciones.Add(input);
        await db.SaveChangesAsync();

        TempData["Exito"] = "Inspección registrada correctamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id)
    {
        var registro = await db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .Include(i => i.Evidencias)
            .FirstOrDefaultAsync(i => i.InspeccionId == id);

        if (registro is null)
            return NotFound();

        return View(registro);
    }

    private async Task<IActionResult> Formulario(Inspeccion registro)
    {
        var ordenes = await db.OrdenesTrabajo
            .AsNoTracking()
            .OrderByDescending(o => o.OrdenId)
            .Select(o => new
            {
                o.OrdenId,
                Descripcion = "Orden #" + o.OrdenId + " - " + o.Servicio
            })
            .ToListAsync();

        ViewData["OrdenId"] = new SelectList(
            ordenes,
            "OrdenId",
            "Descripcion",
            registro.OrdenId);

        ViewData["Accion"] = "Crear";

        return View("Formulario", registro);
    }
}
