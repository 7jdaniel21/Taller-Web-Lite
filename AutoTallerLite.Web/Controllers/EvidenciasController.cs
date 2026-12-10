using AutoTallerLite.ApiClients;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

[Authorize]
public sealed class EvidenciasController(TallerApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Archivo(int id, CancellationToken ct = default)
    {
        var respuesta = await api.DescargarEvidenciaArchivoAsync(id, ct);
        if (respuesta.Unauthorized)
            return Forbid();

        if (respuesta.NotFound || !respuesta.IsSuccess)
            return NotFound();

        var (bytes, contentType, fileName) = respuesta.Value;
        Response.Headers.ContentDisposition = $"inline; filename=\"{fileName.Replace("\"", string.Empty)}\"";
        return File(bytes, contentType);
    }

    [HttpPost]
    [Authorize(Roles = $"{Usuario.RolAdministrador},{Usuario.RolMecanico}")]
    public async Task<IActionResult> SubirOrden(
        int ordenId,
        IFormFile? archivo,
        string? rutaArchivo,
        string? descripcion,
        string? etapa,
        int? inspeccionId,
        string? returnUrl,
        CancellationToken ct = default)
    {
        var respuesta = await api.SubirEvidenciaOrdenAsync(
            ordenId,
            archivo,
            rutaArchivo,
            descripcion,
            etapa,
            inspeccionId,
            ct);

        if (respuesta.Unauthorized)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Entrar", "Cuenta");
        }

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo subir la evidencia.";
        }
        else
        {
            var proveedor = respuesta.Value?.ProveedorAlmacenamiento ?? EvidenciaInspeccion.ProveedorLocal;
            TempData["Exito"] = $"Evidencia registrada correctamente (almacenamiento: {proveedor}).";
        }

        return RedirigirSeguro(returnUrl, ordenId);
    }

    [HttpPost]
    [Authorize(Roles = $"{Usuario.RolAdministrador},{Usuario.RolMecanico}")]
    public async Task<IActionResult> Eliminar(
        int id,
        int ordenId,
        string? returnUrl,
        CancellationToken ct = default)
    {
        var respuesta = await api.EliminarEvidenciaAsync(id, ct);
        if (respuesta.Unauthorized)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Entrar", "Cuenta");
        }

        if (!respuesta.IsSuccess)
        {
            TempData["Error"] = respuesta.Errores?.Values.SelectMany(v => v).FirstOrDefault()
                ?? respuesta.MensajeGeneral
                ?? "No se pudo retirar la evidencia seleccionada.";
        }
        else
        {
            TempData["Exito"] = "Evidencia eliminada del expediente y del gestor documental.";
        }

        return RedirigirSeguro(returnUrl, ordenId);
    }

    private IActionResult RedirigirSeguro(string? returnUrl, int ordenId)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        if (User.IsInRole(Usuario.RolMecanico))
            return RedirectToAction("Orden", "PortalMecanico", new { id = ordenId });

        return RedirectToAction("Detalles", "OrdenesTrabajo", new { id = ordenId });
    }
}

