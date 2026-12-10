using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolCliente)]
public sealed class PortalClienteController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerResumenClienteAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        return View(respuesta.Value ?? new PortalClienteResumenDto());
    }

    [HttpGet]
    public async Task<IActionResult> Orden(int id, CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerOrdenClienteAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral ?? "No se pudo consultar el seguimiento de esta orden.";
            return RedirectToAction(nameof(Index));
        }

        return View(respuesta.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Factura(int id, CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerFacturaClienteAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral ?? "No se pudo consultar la factura solicitada.";
            return RedirectToAction(nameof(Index));
        }

        return View(respuesta.Value);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

