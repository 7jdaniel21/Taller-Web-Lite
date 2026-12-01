using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class MecanicosController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await api.ListarMecanicosAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Mecanico());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("Nombre,Telefono")] Mecanico input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        var respuesta = await api.CrearMecanicoAsync(new MecanicoUpsertDto
        {
            Nombre = input.Nombre,
            Telefono = input.Telefono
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
        var respuesta = await api.ObtenerMecanicoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        return Formulario("Editar", respuesta.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, [Bind("Nombre,Telefono")] Mecanico input, CancellationToken ct)
    {
        input.MecanicoId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        var respuesta = await api.EditarMecanicoAsync(id, new MecanicoUpsertDto
        {
            Nombre = input.Nombre,
            Telefono = input.Telefono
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
        var respuesta = await api.ObtenerMecanicoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        return View(respuesta.Value);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id, CancellationToken ct)
    {
        var respuesta = await api.EliminarMecanicoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerMecanicoAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value);
        }

        return RedirectToAction(nameof(Index));
    }

    private IActionResult Formulario(string accion, Mecanico registro)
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
