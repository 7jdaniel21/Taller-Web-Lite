using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class InspeccionesController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await api.ListarInspeccionesAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public Task<IActionResult> Crear(CancellationToken ct) =>
        Formulario(new Inspeccion(), ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("OrdenId,Kilometraje,CondicionGeneral")] Inspeccion input,
        CancellationToken ct)
    {
        ModelState.Remove(nameof(Inspeccion.OrdenTrabajo));
        if (!ModelState.IsValid)
            return await Formulario(input, ct);

        var respuesta = await api.CrearInspeccionAsync(new InspeccionCreateDto
        {
            OrdenId = input.OrdenId,
            Kilometraje = input.Kilometraje,
            CondicionGeneral = input.CondicionGeneral
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await Formulario(input, ct);
        }

        TempData["Exito"] = "Inspección registrada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerInspeccionAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        return View(respuesta.Value);
    }

    private async Task<IActionResult> Formulario(Inspeccion registro, CancellationToken ct)
    {
        var ordenes = await api.ListarResumenOrdenesAsync(ct);
        ViewData["OrdenId"] = new SelectList(
            ordenes.Value ?? [],
            nameof(OrdenResumenDto.OrdenId),
            nameof(OrdenResumenDto.Descripcion),
            registro.OrdenId);
        ViewData["Accion"] = "Crear";

        return View("Formulario", registro);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}
