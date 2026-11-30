using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ObservacionesOrdenController(
    ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var registros = await db.ObservacionesOrden
            .AsNoTracking()
            .OrderByDescending(o => o.Fecha)
            .ToListAsync();

        return View(registros);
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarOrdenes();

        return View(new ObservacionOrden());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("OrdenId,Descripcion")] ObservacionOrden input)
    {
        ModelState.Remove("OrdenTrabajo");

        var existeOrden = await db.OrdenesTrabajo
            .AnyAsync(o => o.OrdenId == input.OrdenId);

        if (!existeOrden)
        {
            ModelState.AddModelError(
                "OrdenId",
                "Debe seleccionar una orden de trabajo válida.");
        }

        if (string.IsNullOrWhiteSpace(input.Descripcion))
        {
            ModelState.AddModelError(
                "Descripcion",
                "Debe ingresar una observación.");
        }

        if (!ModelState.IsValid)
        {
            await CargarOrdenes(input.OrdenId);
            return View(input);
        }

        input.Fecha = DateTime.Now;
        input.Descripcion = input.Descripcion.Trim();

        db.ObservacionesOrden.Add(input);
        await db.SaveChangesAsync();

        TempData["Exito"] =
            "Observación registrada correctamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id)
    {
        var registro = await db.ObservacionesOrden
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.ObservacionId == id);

        if (registro is null)
            return NotFound();

        return View(registro);
    }

    private async Task CargarOrdenes(int? seleccionada = null)
    {
        var ordenes = await db.OrdenesTrabajo
            .AsNoTracking()
            .OrderByDescending(o => o.OrdenId)
            .Select(o => new
            {
                o.OrdenId,
                Descripcion = "Orden #" + o.OrdenId
                    + " - " + o.Servicio
            })
            .ToListAsync();

        ViewBag.Ordenes = new SelectList(
            ordenes,
            "OrdenId",
            "Descripcion",
            seleccionada);
    }
}