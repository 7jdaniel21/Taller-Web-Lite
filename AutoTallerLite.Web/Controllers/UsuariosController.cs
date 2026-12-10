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
public sealed class UsuariosController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? rol = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ListarUsuariosAsync(rol, q, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        ViewBag.RolesFiltro = new SelectList(Usuario.RolesPermitidos, rol);
        ViewData["RolFiltro"] = rol;
        ViewData["Busqueda"] = q;

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Crear(
        string? rol = null,
        int? clienteId = null,
        int? mecanicoId = null,
        CancellationToken ct = default)
    {
        var modelo = new UsuarioCreateDto
        {
            Rol = Usuario.RolesPermitidos.Contains(rol ?? string.Empty) ? rol! : Usuario.RolMecanico,
            Activo = true,
            ClienteId = clienteId,
            MecanicoId = mecanicoId
        };

        await CargarCatalogosAsync(modelo.ClienteId, modelo.MecanicoId, ct);
        return View("Crear", modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Crear(UsuarioCreateDto input, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            await CargarCatalogosAsync(input.ClienteId, input.MecanicoId, ct);
            return View("Crear", input);
        }

        var respuesta = await api.CrearUsuarioAsync(input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            respuesta.AplicarErroresEn(ModelState);
            await CargarCatalogosAsync(input.ClienteId, input.MecanicoId, ct);
            return View("Crear", input);
        }

        TempData["Exito"] = $"Cuenta '{respuesta.Value.NombreUsuario}' creada con rol {respuesta.Value.Rol}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct = default)
    {
        var respuesta = await api.ObtenerUsuarioAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        var u = respuesta.Value;
        var modelo = new UsuarioUpdateDto
        {
            NombreUsuario = u.NombreUsuario,
            Rol = u.Rol,
            Activo = u.Activo,
            ClienteId = u.ClienteId,
            MecanicoId = u.MecanicoId
        };

        ViewData["UsuarioId"] = id;
        await CargarCatalogosAsync(modelo.ClienteId, modelo.MecanicoId, ct);
        return View("Editar", modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, UsuarioUpdateDto input, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            ViewData["UsuarioId"] = id;
            await CargarCatalogosAsync(input.ClienteId, input.MecanicoId, ct);
            return View("Editar", input);
        }

        var respuesta = await api.EditarUsuarioAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            respuesta.AplicarErroresEn(ModelState);
            ViewData["UsuarioId"] = id;
            await CargarCatalogosAsync(input.ClienteId, input.MecanicoId, ct);
            return View("Editar", input);
        }

        TempData["Exito"] = $"Cuenta '{respuesta.Value.NombreUsuario}' actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AlternarEstado(int id, CancellationToken ct = default)
    {
        var respuesta = await api.AlternarEstadoUsuarioAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo cambiar el estado de la cuenta.";
            return RedirectToAction(nameof(Index));
        }

        var estadoTexto = respuesta.Value.Activo ? "activada" : "desactivada";
        TempData["Exito"] = $"Cuenta '{respuesta.Value.NombreUsuario}' {estadoTexto}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct = default)
    {
        var respuesta = await api.EliminarUsuarioAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo eliminar la cuenta.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Exito"] = "Cuenta de usuario eliminada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> GestorDocumental(CancellationToken ct = default)
    {
        var estado = await api.ObtenerEstadoGestorDocumentalAsync(ct);
        if (estado.Unauthorized)
            return await CerrarSesionExpirada();

        if (estado.ServiceUnavailable)
            ViewData["ErrorApi"] = estado.MensajeGeneral;

        return View(estado.Value ?? new EstadoGestorDocumentalDto());
    }

    private async Task CargarCatalogosAsync(int? clienteId, int? mecanicoId, CancellationToken ct)
    {
        var catalogos = await api.ObtenerCatalogosUsuariosAsync(ct);
        if (catalogos.ServiceUnavailable)
            ViewData["ErrorApi"] = catalogos.MensajeGeneral;

        ViewBag.Clientes = new SelectList(
            catalogos.Value?.Clientes ?? [],
            nameof(Cliente.ClienteId),
            nameof(Cliente.Nombre),
            clienteId);

        ViewBag.Mecanicos = new SelectList(
            catalogos.Value?.Mecanicos ?? [],
            nameof(Mecanico.MecanicoId),
            nameof(Mecanico.Nombre),
            mecanicoId);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}

