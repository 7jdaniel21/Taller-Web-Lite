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
        var respuesta = await api.ListarClientesAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Cliente());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("Nombre,Telefono,Correo")] Cliente input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        var respuesta = await api.CrearClienteAsync(new ClienteUpsertDto
        {
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return Formulario("Crear", input);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerClienteAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        return Formulario("Editar", respuesta.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, [Bind("Nombre,Telefono,Correo")] Cliente input, CancellationToken ct)
    {
        input.ClienteId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        var respuesta = await api.EditarClienteAsync(id, new ClienteUpsertDto
        {
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo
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

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerClienteAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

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
