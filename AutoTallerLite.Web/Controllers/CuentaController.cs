using System.Security.Claims;
using AutoTallerLite.ApiClients;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Controllers;

public sealed class CuentaController(TallerApiClient api) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Entrar(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return IrAlDestino(returnUrl);

        return View(new LoginInput { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Entrar(LoginInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(input);

        var respuesta = await api.LoginAsync(new LoginRequestDto
        {
            NombreUsuario = input.NombreUsuario,
            Password = input.Password
        }, ct);

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            ModelState.AddModelError(string.Empty, respuesta.MensajeGeneral ?? "Usuario o contraseña incorrectos.");
            return View(input);
        }

        var sesion = respuesta.Value;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, sesion.UsuarioId.ToString()),
            new(ClaimTypes.Name, sesion.NombreUsuario),
            new(ClaimTypes.Role, sesion.Rol),
            new(TallerClaimTypes.JwtAccessToken, sesion.Token)
        };

        if (sesion.ClienteId.HasValue)
            claims.Add(new Claim(TallerClaimTypes.ClienteId, sesion.ClienteId.Value.ToString()));

        if (sesion.MecanicoId.HasValue)
            claims.Add(new Claim(TallerClaimTypes.MecanicoId, sesion.MecanicoId.Value.ToString()));

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties
            {
                ExpiresUtc = sesion.ExpiraEnUtc
            });

        return IrAlDestino(input.ReturnUrl, sesion.Rol);
    }

    [HttpGet]
    [Authorize]
    public IActionResult CambiarPassword() =>
        View(new CambiarPasswordRequestDto());

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordRequestDto input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(input);

        var respuesta = await api.CambiarPasswordAsync(input, ct);
        if (respuesta.Unauthorized)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Entrar));
        }

        if (!respuesta.IsSuccess)
        {
            respuesta.AplicarErroresEn(ModelState);
            return View(input);
        }

        TempData["Exito"] = "Tu contraseña ha sido actualizada correctamente.";
        return RedirectToAction(nameof(CambiarPassword));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Info"] = "Has cerrado sesión correctamente.";
        return RedirectToAction(nameof(Entrar));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SinPermiso()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult IrAlDestino(string? returnUrl, string? rolActual = null)
    {
        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var rol = rolActual ?? User.FindFirstValue(ClaimTypes.Role);
        return rol switch
        {
            Usuario.RolMecanico => RedirectToAction("Index", "PortalMecanico"),
            Usuario.RolCliente => RedirectToAction("Index", "PortalCliente"),
            _ => RedirectToAction("Index", "Home")
        };
    }
}
