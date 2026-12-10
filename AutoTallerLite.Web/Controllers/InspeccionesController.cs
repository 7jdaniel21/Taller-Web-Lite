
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
    public async Task<IActionResult> Index(int? ordenId = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarInspeccionesAsync(ordenId, null, ct);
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

    // Búsqueda de inspecciones mediante AJAX
    [HttpGet]
    public async Task<IActionResult> Buscar(
        string? busqueda, CancellationToken ct)
    {
        var respuesta = await api.BuscarInspeccionesAsync(busqueda, ct);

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
                mensaje = "No se pudieron consultar las inspecciones."
            });
        }

        var registros = respuesta.Value ?? [];

        return Json(new
        {
            total = registros.Count,
            registros = registros.Select(i => new
            {
                inspeccionId = i.InspeccionId,
                ordenId = i.OrdenId,
                fecha = i.Fecha.ToString("dd/MM/yyyy HH:mm"),
                kilometraje = i.Kilometraje,
                condicionGeneral = i.CondicionGeneral,
                urlDetalles = Url.Action(
                    nameof(Detalles),
                    new { id = i.InspeccionId })
            })
        });
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(int? ordenId = null, string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarInspeccionesAsync(ordenId, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, i => new
        {
            i.InspeccionId,
            i.OrdenId,
            FechaTexto = i.Fecha.ToString("dd/MM/yyyy HH:mm"),
            KilometrajeTexto = $"{i.Kilometraje:N0} km",
            i.CondicionGeneral,
            OrdenUrl = Url.Action("Detalles", "OrdenesTrabajo", new { id = i.OrdenId }),
            DetallesUrl = Url.Action(nameof(Detalles), new { id = i.InspeccionId })
        });
    }

    [HttpGet]
    public Task<IActionResult> Crear(int? ordenId = null, CancellationToken ct = default) =>
        Formulario(new Inspeccion { OrdenId = ordenId ?? 0 }, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("OrdenId,Kilometraje,CondicionGeneral")] Inspeccion input,
        CancellationToken ct)
    {
        ModelState.Remove(nameof(Inspeccion.OrdenTrabajo));

        if (!ModelState.IsValid)
            return await Formulario(input, ct);

        var respuesta = await api.CrearInspeccionAsync(
            new InspeccionCreateDto
            {
                OrdenId = input.OrdenId,
                Kilometraje = input.Kilometraje,
                CondicionGeneral = input.CondicionGeneral
            }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await Formulario(input, ct);
        }

        TempData["Exito"] = "Inspección registrada correctamente. Ya puedes adjuntar evidencias fotográficas o documentales.";

        return RedirectToAction(nameof(Detalles), new { id = respuesta.Value.InspeccionId });
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(
        int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerInspeccionAsync(id, ct);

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarEvidencia(
        int id,
        string? rutaArchivo,
        string? descripcion,
        IFormFile? archivo,
        string? etapa,
        CancellationToken ct)
    {
        var inspeccionResp = await api.ObtenerInspeccionAsync(id, ct);
        if (inspeccionResp.Unauthorized)
            return await CerrarSesionExpirada();

        if (inspeccionResp.NotFound || inspeccionResp.Value is null)
            return NotFound();

        var respuesta = await api.SubirEvidenciaOrdenAsync(
            inspeccionResp.Value.OrdenId,
            archivo,
            rutaArchivo,
            descripcion,
            string.IsNullOrWhiteSpace(etapa) ? EvidenciaInspeccion.EtapaRecepcion : etapa,
            inspeccionId: id,
            ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            var mensaje = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo registrar la evidencia de la inspección.";
            TempData["Error"] = mensaje;
            return RedirectToAction(nameof(Detalles), new { id });
        }

        var proveedor = respuesta.Value?.ProveedorAlmacenamiento ?? EvidenciaInspeccion.ProveedorLocal;
        TempData["Exito"] = $"Evidencia registrada correctamente en la inspección (almacenamiento: {proveedor}).";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarEvidencia(int id, int evidenciaId, CancellationToken ct)
    {
        var respuesta = await api.EliminarEvidenciaInspeccionAsync(id, evidenciaId, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            var mensaje = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo retirar la evidencia seleccionada.";
            TempData["Error"] = mensaje;
            return RedirectToAction(nameof(Detalles), new { id });
        }

        TempData["Exito"] = "Evidencia retirada de la inspección y del gestor documental.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    private async Task<IActionResult> Formulario(
        Inspeccion registro, CancellationToken ct)
    {
        var ordenes = await api.ListarResumenOrdenesAsync(ct);
        if (ordenes.ServiceUnavailable)
            ViewData["ErrorApi"] = ordenes.MensajeGeneral;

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
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Entrar", "Cuenta");
    }
}
