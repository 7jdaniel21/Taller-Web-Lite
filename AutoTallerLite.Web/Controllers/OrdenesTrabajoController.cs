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
public sealed class OrdenesTrabajoController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? estado = null,
        int? mecanicoId = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ListarOrdenesAsync(estado, mecanicoId, null, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.ServiceUnavailable)
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;

        var mecanicos = await api.ListarMecanicosAsync(ct);
        ViewBag.MecanicosFiltro = new SelectList(
            mecanicos.Value ?? [],
            nameof(Mecanico.MecanicoId),
            nameof(Mecanico.Nombre),
            mecanicoId);
        ViewBag.EstadosFiltro = new SelectList(OrdenTrabajo.EstadosPermitidos, estado);
        ViewData["FiltroActivo"] = !string.IsNullOrWhiteSpace(estado) || mecanicoId.HasValue;

        return View(respuesta.Value ?? []);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(
        string? estado = null,
        int? mecanicoId = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var respuesta = await api.ListarOrdenesAsync(estado, mecanicoId, q, ct);
        return await this.ResponderConsultaAjaxAsync(respuesta, q, o => new
        {
            o.OrdenId,
            FechaTexto = o.Fecha.ToString("dd/MM/yyyy HH:mm"),
            o.VehiculoPlaca,
            o.VehiculoDescripcion,
            o.ClienteNombre,
            o.MecanicoNombre,
            o.Servicio,
            CostoTexto = $"L {o.Costo:N2}",
            o.Estado,
            o.CantidadServicios,
            o.FacturaEmitidaId,
            DetallesUrl = Url.Action(nameof(Detalles), new { id = o.OrdenId }),
            EditarUrl = Url.Action(nameof(Editar), new { id = o.OrdenId }),
            FacturarUrl = Url.Action("Crear", "Facturas", new { ordenId = o.OrdenId }),
            VerFacturaUrl = o.FacturaEmitidaId.HasValue
                ? Url.Action("Detalles", "Facturas", new { id = o.FacturaEmitidaId.Value })
                : null
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalles(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerDetalleOrdenAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        var catalogo = await api.ListarServiciosAsync(ct);
        ViewBag.CatalogoServicios = catalogo.Value ?? [];

        return View(respuesta.Value);
    }

    [HttpGet]
    public Task<IActionResult> Crear(int? vehiculoId = null, CancellationToken ct = default) =>
        MostrarFormulario("Crear", new OrdenUpsertDto
        {
            VehiculoId = vehiculoId ?? 0,
            Estado = OrdenTrabajo.EstadoPendiente
        }, null, false, ct);

    [HttpPost]
    public async Task<IActionResult> Crear(OrdenUpsertDto input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await MostrarFormulario("Crear", input, null, false, ct);

        var respuesta = await api.CrearOrdenAsync(input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await MostrarFormulario("Crear", input, null, false, ct);
        }

        TempData["Exito"] = $"Orden #{respuesta.Value.OrdenId} creada correctamente. Ya puedes detallar servicios o registrar seguimiento.";
        return RedirectToAction(nameof(Detalles), new { id = respuesta.Value.OrdenId });
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerDetalleOrdenAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        var orden = respuesta.Value.Orden;
        return await MostrarFormulario("Editar", new OrdenUpsertDto
        {
            VehiculoId = orden.VehiculoId,
            MecanicoId = orden.MecanicoId,
            Servicio = orden.Servicio,
            Costo = orden.Costo,
            Estado = orden.Estado
        }, id, respuesta.Value.Servicios.Count > 0, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, OrdenUpsertDto input, CancellationToken ct)
    {
        var detalleActual = await api.ObtenerDetalleOrdenAsync(id, ct);
        var tieneServicios = (detalleActual.Value?.Servicios.Count ?? 0) > 0;

        if (!ModelState.IsValid)
            return await MostrarFormulario("Editar", input, id, tieneServicios, ct);

        var respuesta = await api.EditarOrdenAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return await MostrarFormulario("Editar", input, id, tieneServicios, ct);
        }

        TempData["Exito"] = $"Orden #{id} actualizada correctamente.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoOrdenDto input, CancellationToken ct)
    {
        var respuesta = await api.CambiarEstadoOrdenAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var mensaje = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo actualizar el estado de la orden.";
            TempData["Error"] = mensaje;
            return RedirectToAction(nameof(Detalles), new { id });
        }

        TempData["Exito"] = $"Estado de la orden #{id} actualizado a «{input.EstadoNuevo}» y registrado en el historial.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> AgregarServicio(int id, OrdenServicioCreateDto input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Selecciona un servicio válido del catálogo e ingresa un costo estimado válido.";
            return RedirectToAction(nameof(Detalles), new { id });
        }

        var respuesta = await api.AgregarServicioOrdenAsync(id, input, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var mensaje = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo agregar el servicio a la orden.";
            TempData["Error"] = mensaje;
            return RedirectToAction(nameof(Detalles), new { id });
        }

        TempData["Exito"] = "Servicio agregado al desglose y costo estimado actualizado.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> QuitarServicio(int id, int ordenServicioId, CancellationToken ct)
    {
        var respuesta = await api.QuitarServicioOrdenAsync(id, ordenServicioId, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (!respuesta.IsSuccess)
        {
            var mensaje = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo retirar el servicio de la orden.";
            TempData["Error"] = mensaje;
            return RedirectToAction(nameof(Detalles), new { id });
        }

        TempData["Exito"] = "Servicio retirado del desglose y costo estimado recalculado.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await api.ObtenerDetalleOrdenAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (respuesta.ServiceUnavailable || respuesta.Value is null)
        {
            TempData["Error"] = respuesta.MensajeGeneral;
            return RedirectToAction(nameof(Index));
        }

        return View(respuesta.Value.Orden);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id, CancellationToken ct)
    {
        var respuesta = await api.EliminarOrdenAsync(id, ct);
        if (respuesta.Unauthorized)
            return await CerrarSesionExpirada();

        if (respuesta.NotFound)
            return NotFound();

        if (!respuesta.IsSuccess)
        {
            var actual = await api.ObtenerDetalleOrdenAsync(id, ct);
            if (actual.NotFound || actual.Value is null)
                return NotFound();

            respuesta.AplicarErroresEn(ModelState);
            return View(nameof(Eliminar), actual.Value.Orden);
        }

        TempData["Exito"] = "Orden de trabajo eliminada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> MostrarFormulario(
        string accion,
        OrdenUpsertDto input,
        int? ordenId,
        bool tieneServiciosDesglosados,
        CancellationToken ct)
    {
        var vehiculos = await api.ListarVehiculosAsync(null, ct);
        var mecanicos = await api.ListarMecanicosAsync(ct);

        if (vehiculos.Unauthorized || mecanicos.Unauthorized)
            return await CerrarSesionExpirada();

        if (vehiculos.ServiceUnavailable || mecanicos.ServiceUnavailable)
            ViewData["ErrorApi"] = vehiculos.MensajeGeneral ?? mecanicos.MensajeGeneral;

        ViewData["FaltanVehiculos"] = vehiculos.IsSuccess && vehiculos.Value?.Count == 0;
        ViewData["FaltanMecanicos"] = mecanicos.IsSuccess && mecanicos.Value?.Count == 0;

        var opcionesVehiculos = (vehiculos.Value ?? [])
            .Select(v => new
            {
                v.VehiculoId,
                Etiqueta = $"{v.Placa} — {v.Marca} {v.Modelo} ({v.Cliente.Nombre})"
            })
            .ToList();

        ViewBag.Vehiculos = new SelectList(opcionesVehiculos, "VehiculoId", "Etiqueta", input.VehiculoId);
        ViewBag.Mecanicos = new SelectList(
            mecanicos.Value ?? [],
            nameof(Mecanico.MecanicoId),
            nameof(Mecanico.Nombre),
            input.MecanicoId);
        ViewBag.Estados = new SelectList(OrdenTrabajo.EstadosPermitidos, input.Estado);

        ViewData["Accion"] = accion;
        ViewData["OrdenId"] = ordenId;
        ViewData["TieneServiciosDesglosados"] = tieneServiciosDesglosados;

        return View("Formulario", input);
    }

    private async Task<IActionResult> CerrarSesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Entrar", "Cuenta");
    }
}
