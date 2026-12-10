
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
public sealed class ObservacionesOrdenController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? ordenId = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarObservacionesAsync(ordenId, null, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        var ordenes = await api.ListarResumenOrdenesAsync(ct);
        ViewBag.OrdenesFiltro = new SelectList(
            ordenes.Value ?? [],
            nameof(OrdenResumenDto.OrdenId),
            nameof(OrdenResumenDto.Descripcion),
            ordenId);
        ViewData["OrdenFiltroId"] = ordenId;

        return View(respuesta.Value ?? []);
    }

    // Búsqueda de observaciones mediante AJAX
    [HttpGet]
    public async Task<IActionResult> Buscar(
        string? busqueda, CancellationToken ct)
    {
        var respuesta = await api.BuscarObservacionesAsync(busqueda, ct);

        if (respuesta.Unauthorized)
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return Unauthorized();
        }

        if (!respuesta.IsSuccess)
        {
            return StatusCode(502, new
            {
                mensaje = "No se pudieron consultar las observaciones."
            });
        }

        var registros = respuesta.Value ?? [];

        return Json(new
        {
            total = registros.Count,
            registros = registros.Select(o => new
            {
                observacionId = o.ObservacionId,
                ordenId = o.OrdenId,
                fecha = o.Fecha.ToString("dd/MM/yyyy HH:mm"),
                descripcion = o.Descripcion,
                urlDetalles = Url.Action(
                    nameof(Detalles),
                    new { id = o.ObservacionId })
            })
        });
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(int? ordenId = null, string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarObservacionesAsync(ordenId, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, o => new
        {
            o.ObservacionId,
            o.OrdenId,
            FechaTexto = o.Fecha.ToString("dd/MM/yyyy HH:mm"),
            o.Descripcion,
            OrdenUrl = Url.Action("Detalles", "OrdenesTrabajo", new { id = o.OrdenId }),
            DetallesUrl = Url.Action(nameof(Detalles), new { id = o.ObservacionId })
        });
    }

    [HttpGet]
    public async Task<IActionResult> Crear(int? ordenId = null, CancellationToken ct = default)
    {
        await CargarOrdenes(ordenId, ct);

        return View(new ObservacionOrden { OrdenId = ordenId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("OrdenId,Descripcion")] ObservacionOrden input,
        CancellationToken ct)
    {
        ModelState.Remove(nameof(ObservacionOrden.OrdenTrabajo));

        if (!ModelState.IsValid)
        {
            await CargarOrdenes(input.OrdenId, ct);

            return View(input);
        }

        var respuesta = await api.CrearObservacionAsync(
            new ObservacionCreateDto
            {
                OrdenId = input.OrdenId,
                Descripcion = input.Descripcion
            }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);

            await CargarOrdenes(input.OrdenId, ct);

            return View(input);
        }

        TempData["Exito"] = "Observación registrada correctamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(
        int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerObservacionAsync(id, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        return View(respuesta.Value);
    }

    private async Task CargarOrdenes(
        int? seleccionada, CancellationToken ct)
    {
        var ordenes = await api.ListarResumenOrdenesAsync(ct);
        if (ordenes.ServiceUnavailable)
            ViewData["ErrorApi"] = ordenes.MensajeGeneral;

        ViewBag.Ordenes = new SelectList(
            ordenes.Value ?? [],
            nameof(OrdenResumenDto.OrdenId),
            nameof(OrdenResumenDto.Descripcion),
            seleccionada);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Entrar", "Cuenta");
    }
}
