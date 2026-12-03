using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ServiciosController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await api.ListarServiciosAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarServiciosAsync(q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, s => new
        {
            s.ServicioId,
            s.Nombre,
            Descripcion = string.IsNullOrWhiteSpace(s.Descripcion) ? null : s.Descripcion,
            PrecioTexto = $"L {s.PrecioReferencia:N2}",
            EditarUrl = Url.Action(nameof(Editar), new { id = s.ServicioId }),
            EliminarUrl = Url.Action(nameof(Eliminar), new { id = s.ServicioId })
        });
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Servicio());

    [HttpPost]
    public async Task<IActionResult> Crear(
        [Bind("Nombre,Descripcion,PrecioReferencia")] Servicio input,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        var respuesta = await api.CrearServicioAsync(new ServicioUpsertDto
        {
            Nombre = input.Nombre,
            Descripcion = input.Descripcion,
            PrecioReferencia = input.PrecioReferencia
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return Formulario("Crear", input);
        }

        TempData["Exito"] = "Servicio agregado al catálogo correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerServicioAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        return Formulario("Editar", respuesta.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(
        int id,
        [Bind("Nombre,Descripcion,PrecioReferencia")] Servicio input,
        CancellationToken ct)
    {
        input.ServicioId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        var respuesta = await api.EditarServicioAsync(id, new ServicioUpsertDto
        {
            Nombre = input.Nombre,
            Descripcion = input.Descripcion,
            PrecioReferencia = input.PrecioReferencia
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return Formulario("Editar", input);
        }

        TempData["Exito"] = "Servicio del catálogo actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerServicioAsync(id, ct);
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
        var respuesta = await api.EliminarServicioAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerServicioAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value);
        }

        TempData["Exito"] = "Servicio eliminado del catálogo correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Formulario(string accion, Servicio registro)
    {
        ViewData["Accion"] = accion;
        return View("Formulario", registro);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

