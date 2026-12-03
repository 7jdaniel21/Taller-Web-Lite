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
public sealed class FacturasController(TallerApiClient api) : Controller
{
    private static readonly string[] EstadosFactura = [Factura.EstadoEmitida, Factura.EstadoAnulada];

    [HttpGet]
    public async Task<IActionResult> Index(string? estado = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarFacturasAsync(estado, null, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        ViewBag.EstadosFiltro = new SelectList(EstadosFactura, estado);
        ViewData["FiltroActivo"] = !string.IsNullOrWhiteSpace(estado);

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ListarFacturasAsync(estado, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, f => new
        {
            f.FacturaId,
            f.NumeroFactura,
            FechaTexto = f.FechaEmision.ToString("dd/MM/yyyy HH:mm"),
            f.OrdenId,
            f.NombreCliente,
            RtnTexto = string.IsNullOrWhiteSpace(f.RTNCliente) ? "Consumidor final" : f.RTNCliente,
            TotalTexto = $"L {f.Total:N2}",
            f.Estado,
            OrdenUrl = Url.Action("Detalles", "OrdenesTrabajo", new { id = f.OrdenId }),
            DetallesUrl = Url.Action(nameof(Detalles), new { id = f.FacturaId })
        });
    }

    [HttpGet]
    public async Task<IActionResult> Crear(int? ordenId = null, CancellationToken ct = default)
    {
        if (!ordenId.HasValue)
        {
            var finalizadas = await api.ListarOrdenesAsync(OrdenTrabajo.EstadoFinalizada, null, null, ct);
            if (finalizadas.Unauthorized)
                return await CerrarSesionExpirada();

            if (finalizadas.ServiceUnavailable)
                ViewData["ErrorApi"] = finalizadas.MensajeGeneral;

            var disponibles = (finalizadas.Value ?? [])
                .Where(o => !o.FacturaEmitidaId.HasValue)
                .ToList();

            ViewBag.OrdenesFacturables = disponibles;
            return View("SeleccionarOrden", disponibles);
        }

        var previa = await api.PrepararFacturaDesdeOrdenAsync(ordenId.Value, ct);
        if (previa.Unauthorized)
            return await CerrarSesionExpirada();

        if (previa.NotFound)
            return NotFound();

        if (previa.ServiceUnavailable || previa.Value is null)
        {
            TempData["Error"] = previa.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        if (previa.Value.FacturaExistenteId.HasValue)
        {
            TempData["Exito"] = "Esta orden ya cuenta con una factura emitida activa.";
            return RedirectToAction(nameof(Detalles), new { id = previa.Value.FacturaExistenteId.Value });
        }

        if (!string.Equals(previa.Value.EstadoOrden, OrdenTrabajo.EstadoFinalizada, StringComparison.Ordinal))
        {
            TempData["Error"] = $"La orden #{ordenId.Value} está en estado «{previa.Value.EstadoOrden}». Finalízala antes de emitir factura.";
            return RedirectToAction("Detalles", "OrdenesTrabajo", new { id = ordenId.Value });
        }

        var modelo = new FacturaCreateDto
        {
            OrdenId = previa.Value.OrdenId,
            CAIId = previa.Value.CaisVigentes.FirstOrDefault()?.CAIId ?? 0,
            NombreCliente = previa.Value.NombreCliente,
            Detalles = previa.Value.LineasSugeridas.ToList()
        };

        ViewBag.Previa = previa.Value;
        return View(modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Crear(FacturaCreateDto input, CancellationToken ct)
    {
        input.Detalles ??= [];
        if (input.Detalles.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Agrega al menos un servicio o concepto al detalle de la factura.");
        }

        if (!ModelState.IsValid)
            return await RecargarVistaCreacion(input, ct);

        var respuesta = await api.EmitirFacturaAsync(input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await RecargarVistaCreacion(input, ct);
        }

        TempData["Exito"] = $"Factura {respuesta.Value.NumeroFactura} emitida correctamente.";
        return RedirectToAction(nameof(Detalles), new { id = respuesta.Value.FacturaId });
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerFacturaAsync(id, ct);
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
    public async Task<IActionResult> Anular(int id, CancellationToken ct)
    {
        var respuesta = await api.AnularFacturaAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.MensajeGeneral ?? "No se pudo anular el comprobante.";
            return RedirectToAction(nameof(Detalles), new { id });
        }

        TempData["Exito"] = $"La factura {respuesta.Value?.NumeroFactura} fue marcada como Anulada conservando su trazabilidad.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    private async Task<IActionResult> RecargarVistaCreacion(FacturaCreateDto input, CancellationToken ct)
    {
        var previa = await api.PrepararFacturaDesdeOrdenAsync(input.OrdenId, ct);
        if (previa.Value is null)
        {
            TempData["Error"] = previa.MensajeGeneral ?? "No se pudo cargar la información de la orden.";
            return RedirectToAction(nameof(Index));
        }

        if (input.Detalles.Count == 0)
        {
            input.Detalles = previa.Value.LineasSugeridas.ToList();
        }

        ViewBag.Previa = previa.Value;
        return View(input);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

