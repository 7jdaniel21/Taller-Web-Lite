using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolMecanico)]
public sealed class PortalMecanicoController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerResumenMecanicoAsync(estado, q, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        ViewData["EstadoFiltro"] = estado;
        ViewData["Busqueda"] = q;

        return View(respuesta.Value ?? new PortalMecanicoResumenDto());
    }

    [HttpGet]
    public async Task<IActionResult> Orden(int id, CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerOrdenMecanicoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral ?? "No tienes acceso a esta orden de trabajo.";
            return RedirectToAction(nameof(Index));
        }

        var gestor = await api.ObtenerEstadoGestorDocumentalAsync(ct);
        ViewBag.EstadoGestor = gestor.Value;

        return View(respuesta.Value);
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoOrdenDto input, CancellationToken ct = default)
    {
        var respuesta = await api.CambiarEstadoOrdenMecanicoAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo actualizar el estado de la orden.";
        }
        else
        {
            TempData["Exito"] = $"Estado actualizado a \"{input.EstadoNuevo}\". El cliente ya puede ver el avance en su línea de tiempo.";
        }

        return RedirectToAction(nameof(Orden), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> AgregarObservacion(int id, string descripcion, CancellationToken ct = default)
    {
        var respuesta = await api.AgregarObservacionMecanicoAsync(
            id,
            new ObservacionCreateDto { OrdenId = id, Descripcion = descripcion ?? string.Empty },
            ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo registrar la observación técnica.";
        }
        else
        {
            TempData["Exito"] = "Observación técnica agregada a la bitácora y al timeline de la orden.";
        }

        return RedirectToAction(nameof(Orden), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RegistrarInspeccion(
        int id,
        int kilometraje,
        string condicionGeneral,
        CancellationToken ct = default)
    {
        var respuesta = await api.RegistrarInspeccionMecanicoAsync(
            id,
            new InspeccionCreateDto
            {
                OrdenId = id,
                Kilometraje = kilometraje,
                CondicionGeneral = condicionGeneral ?? string.Empty
            },
            ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo registrar la inspección.";
        }
        else
        {
            TempData["Exito"] = "Inspección registrada correctamente. Ahora puedes adjuntar evidencias vinculadas si lo deseas.";
        }

        return RedirectToAction(nameof(Orden), new { id });
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

