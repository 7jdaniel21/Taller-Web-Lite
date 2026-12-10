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
public sealed class CaiController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? estado = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarCaisAsync(estado, null, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        ViewBag.EstadosFiltro = new SelectList(CAI.EstadosPermitidos, estado);
        ViewData["FiltroActivo"] = !string.IsNullOrWhiteSpace(estado);

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ListarCaisAsync(estado, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, c => new
        {
            c.CAIId,
            c.CodigoCAI,
            c.PrefijoNumeracion,
            RangoTexto = $"{c.RangoInicial} – {c.RangoFinal}",
            c.ProximoNumeroFactura,
            c.CorrelativosDisponibles,
            FechaLimiteTexto = c.FechaLimiteEmision.ToString("dd/MM/yyyy"),
            c.Estado,
            c.EstaVencido,
            c.VigenteParaEmision,
            EditarUrl = Url.Action(nameof(Editar), new { id = c.CAIId }),
            EliminarUrl = Url.Action(nameof(Eliminar), new { id = c.CAIId })
        });
    }

    [HttpGet]
    public IActionResult Crear() => MostrarFormulario("Crear", new CaiUpsertDto(), null);

    [HttpPost]
    public async Task<IActionResult> Crear(CaiUpsertDto input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return MostrarFormulario("Crear", input, null);

        var respuesta = await api.CrearCaiAsync(input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return MostrarFormulario("Crear", input, null);
        }

        TempData["Exito"] = "Autorización CAI registrada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerCaiAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        var cai = respuesta.Value;
        return MostrarFormulario("Editar", new CaiUpsertDto
        {
            CodigoCAI = cai.CodigoCAI,
            TipoDocumento = cai.TipoDocumento,
            Establecimiento = cai.Establecimiento,
            PuntoEmision = cai.PuntoEmision,
            RangoInicial = cai.RangoInicial,
            RangoFinal = cai.RangoFinal,
            FechaLimiteEmision = cai.FechaLimiteEmision,
            CorrelativoActual = cai.CorrelativoActual,
            Estado = cai.Estado
        }, id);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, CaiUpsertDto input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return MostrarFormulario("Editar", input, id);

        var respuesta = await api.EditarCaiAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return MostrarFormulario("Editar", input, id);
        }

        TempData["Exito"] = "Autorización CAI actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerCaiAsync(id, ct);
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

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id, CancellationToken ct)
    {
        var respuesta = await api.EliminarCaiAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerCaiAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value);
        }

        TempData["Exito"] = "Autorización CAI eliminada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult MostrarFormulario(string accion, CaiUpsertDto input, int? caiId)
    {
        ViewBag.Estados = new SelectList(CAI.EstadosPermitidos, input.Estado);
        ViewData["Accion"] = accion;
        ViewData["CAIId"] = caiId;
        return View("Formulario", input);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

