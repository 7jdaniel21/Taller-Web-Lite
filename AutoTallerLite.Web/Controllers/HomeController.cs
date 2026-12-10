using System.Diagnostics;
using AutoTallerLite.ApiClients;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

public sealed class HomeController(TallerApiClient api) : Controller
{
    [Authorize]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (User.IsInRole(Usuario.RolMecanico))
            return RedirectToAction("Index", "PortalMecanico");

        if (User.IsInRole(Usuario.RolCliente))
            return RedirectToAction("Index", "PortalCliente");

        if (!User.IsInRole(Usuario.RolAdministrador))
            return RedirectToAction("SinPermiso", "Cuenta");

        var respuesta = await api.ObtenerDashboardAsync(ct);
        if (respuesta.Unauthorized)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Entrar", "Cuenta");
        }

        if (respuesta.ServiceUnavailable)
        {
            ViewData["ErrorApi"] = respuesta.MensajeGeneral;
        }

        return View(respuesta.Value ?? new DashboardViewModel());
    }

    public IActionResult Privacy() => View();

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
