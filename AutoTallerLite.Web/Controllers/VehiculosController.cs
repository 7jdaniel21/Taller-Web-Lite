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
    public async Task<IActionResult> Index(int? clienteId = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarVehiculosAsync(clienteId, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        var clientes = await api.ListarClientesAsync(ct);
        var listaClientes = clientes.Value ?? [];
        ViewBag.ClientesFiltro = new SelectList(
            listaClientes,
            nameof(Cliente.ClienteId),
            nameof(Cliente.Nombre),
            clienteId);

        if (clienteId.HasValue)
        {
            ViewData["ClienteFiltroId"] = clienteId.Value;
            ViewData["ClienteFiltroNombre"] = listaClientes.FirstOrDefault(c => c.ClienteId == clienteId.Value)?.Nombre;
        }

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(int? clienteId = null, string? q = null, CancellationToken ct = default)
    {
        var respuesta = await api.ListarVehiculosAsync(clienteId, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, v => new
        {
            v.VehiculoId,
            v.Placa,
            v.Marca,
            v.Modelo,
            v.Anio,
            v.ClienteId,
            ClienteNombre = v.Cliente?.Nombre ?? $"Cliente #{v.ClienteId}",
            ClienteDetallesUrl = Url.Action("Detalles", "Clientes", new { id = v.ClienteId }),
            NuevaOrdenUrl = Url.Action("Crear", "OrdenesTrabajo", new { vehiculoId = v.VehiculoId }),
            EditarUrl = Url.Action(nameof(Editar), new { id = v.VehiculoId }),
            EliminarUrl = Url.Action(nameof(Eliminar), new { id = v.VehiculoId })
        });
    }

    [HttpGet]
    public Task<IActionResult> Crear(int? clienteId = null, CancellationToken ct = default) =>
        MostrarFormulario("Crear", new VehiculoInput
        {
            ClienteId = clienteId ?? 0,
            Anio = DateTime.Now.Year
        }, null, ct);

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

        TempData["Exito"] = "Vehículo registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerVehiculoAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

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

        TempData["Exito"] = "Vehículo actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerVehiculoAsync(id, ct);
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

        TempData["Exito"] = "Vehículo eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> MostrarFormulario(
        string accion,
        VehiculoInput input,
        int? id,
        CancellationToken ct)
    {
        var clientes = await api.ListarClientesAsync(ct);
        if (clientes.ServiceUnavailable)
            ViewData["ErrorApi"] = clientes.MensajeGeneral;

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
