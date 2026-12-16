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

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarMecanicosAsync(q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, m => new
        {
            m.MecanicoId,
            m.DNI,
            m.Nombre,
            m.Telefono,
            m.Correo,
            m.Domicilio,
            m.Especialidad,
            EditarUrl = Url.Action(nameof(Editar), new { id = m.MecanicoId }),
            EliminarUrl = Url.Action(nameof(Eliminar), new { id = m.MecanicoId })
        });
    }

    [HttpGet]
    public IActionResult Crear() => Formulario("Crear", new Mecanico());

    [HttpPost]
    public async Task<IActionResult> Crear([Bind("DNI,Nombre,Telefono,Correo,Domicilio,Especialidad")] Mecanico input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Formulario("Crear", input);

        var respuesta = await api.CrearMecanicoAsync(new MecanicoUpsertDto
        {
            DNI = input.DNI,
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo,
            Domicilio = input.Domicilio,
            Especialidad = input.Especialidad
        }, ct);

        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return Formulario("Crear", input);
        }

        TempData["Exito"] = "Mecánico registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerMecanicoAsync(id, ct);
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
    public async Task<IActionResult> Editar(int id, [Bind("DNI,Nombre,Telefono,Correo,Domicilio,Especialidad")] Mecanico input, CancellationToken ct)
    {
        input.MecanicoId = id;
        if (!ModelState.IsValid)
            return Formulario("Editar", input);

        var respuesta = await api.EditarMecanicoAsync(id, new MecanicoUpsertDto
        {
            DNI = input.DNI,
            Nombre = input.Nombre,
            Telefono = input.Telefono,
            Correo = input.Correo,
            Domicilio = input.Domicilio,
            Especialidad = input.Especialidad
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

        TempData["Exito"] = "Datos del mecánico actualizados correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerMecanicoAsync(id, ct);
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

        TempData["Exito"] = "Mecánico eliminado correctamente.";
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
