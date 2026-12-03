using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

public static class AjaxControllerExtensions
{
    /// <summary>
    /// Estandariza las respuestas JSON de búsqueda y filtrado AJAX para todos los módulos del sistema.
    /// Gestiona automáticamente sesiones expiradas (401) e indisponibilidad del servicio API (503).
    /// </summary>
    public static async Task<IActionResult> ResponderConsultaAjaxAsync<TOrigen, TDestino>(
        this Controller controller,
        ApiResult<IReadOnlyList<TOrigen>> respuesta,
        string? q,
        Func<TOrigen, TDestino> proyeccion)
    {
        if (respuesta.Unauthorized)
        {
            await controller.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return controller.Unauthorized(new
            {
                ok = false,
                sesionExpirada = true,
                redireccion = controller.Url.Action("Entrar", "Cuenta")
            });
        }

        if (!respuesta.IsSuccess)
        {
            return controller.StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                ok = false,
                mensaje = respuesta.MensajeGeneral ?? ApiResult.MensajeApiNoDisponible
            });
        }

        var items = (respuesta.Value ?? []).Select(proyeccion).ToList();
        return controller.Json(new ConsultaAjaxResponse<TDestino>
        {
            Ok = true,
            Total = items.Count,
            Consulta = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            Items = items
        });
    }
}

