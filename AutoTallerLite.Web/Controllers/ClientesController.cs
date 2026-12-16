using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ClientesController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await api.ListarClientesResumenAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarClientesResumenAsync(q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, c => new
        {
            c.ClienteId,
            c.DNI,
            c.Nombre,
            c.Telefono,
            Correo = string.IsNullOrWhiteSpace(c.Correo) ? null : c.Correo,
            c.Direccion,
            c.Ciudad,
            c.CantidadVehiculos,
            DetallesUrl = Url.Action(nameof(Detalles), new { id = c.ClienteId }),
            EditarUrl = Url.Action(nameof(Editar), new { id = c.ClienteId }),
            EliminarUrl = Url.Action(nameof(Eliminar), new { id = c.ClienteId })
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerDetalleClienteAsync(id, ct);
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

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Cliente());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("DNI,Nombre,Telefono,Correo,Direccion,Ciudad")] Cliente input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        var respuesta = await api.CrearClienteAsync(new ClienteUpsertDto
        {
            DNI = input.DNI,
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo,
            Direccion = input.Direccion,
            Ciudad = input.Ciudad
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return Formulario("Crear", input);
        }

        TempData["Exito"] = "Cliente registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerClienteAsync(id, ct);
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
    public async Task<IActionResult> Editar(int id, [Bind("DNI,Nombre,Telefono,Correo,Direccion,Ciudad")] Cliente input, CancellationToken ct)
    {
        input.ClienteId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        var respuesta = await api.EditarClienteAsync(id, new ClienteUpsertDto
        {
            DNI = input.DNI,
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo,
            Direccion = input.Direccion,
            Ciudad = input.Ciudad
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

        TempData["Exito"] = "Datos del cliente actualizados correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerClienteAsync(id, ct);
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
        var respuesta = await api.EliminarClienteAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerClienteAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value);
        }

        TempData["Exito"] = "Cliente eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Formulario(string accion, Cliente registro)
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
