using AutoTallerLite.ApiClients;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutoTallerLite.Controllers;

[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class VehiculosController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await api.ListarVehiculosAsync(ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public Task<IActionResult> Crear(CancellationToken ct) =>
        MostrarFormulario("Crear", new VehiculoInput(), null, ct);

    [HttpPost]
    public async Task<IActionResult> Crear(VehiculoInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await MostrarFormulario("Crear", input, null, ct);

        var respuesta = await api.CrearVehiculoAsync(input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await MostrarFormulario("Crear", input, null, ct);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerVehiculoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        var vehiculo = respuesta.Value;
        return await MostrarFormulario("Editar", new VehiculoInput
        {
            ClienteId = vehiculo.ClienteId,
            Placa = vehiculo.Placa,
            Marca = vehiculo.Marca,
            Modelo = vehiculo.Modelo,
            Anio = vehiculo.Anio
        }, id, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, VehiculoInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await MostrarFormulario("Editar", input, id, ct);

        var respuesta = await api.EditarVehiculoAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await MostrarFormulario("Editar", input, id, ct);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerVehiculoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound || respuesta.Value is null)
            return NotFound();

        return View(respuesta.Value);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id, CancellationToken ct)
    {
        var respuesta = await api.EliminarVehiculoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerVehiculoAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> MostrarFormulario(
        string accion,
        VehiculoInput input,
        int? id,
        CancellationToken ct)
    {
        var clientes = await api.ListarClientesAsync(ct);
        ViewBag.Clientes = new SelectList(
            clientes.Value ?? [],
            nameof(Cliente.ClienteId),
            nameof(Cliente.Nombre),
            input.ClienteId);
        ViewData["VehiculoId"] = id;
        ViewData["Accion"] = accion;
        return View("Formulario", input);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}
