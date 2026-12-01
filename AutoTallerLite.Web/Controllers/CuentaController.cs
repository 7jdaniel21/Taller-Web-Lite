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

        ApiResult<LoginResponseDto> respuesta;
        try
        {
            respuesta = await api.LoginAsync(new LoginRequestDto
            {
                NombreUsuario = input.NombreUsuario,
                Password = input.Password
            }, ct);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "No se pudo conectar con AutoTallerLite.Api. Verifica que el proyecto API esté en ejecución.");
            return View(input);
        }

        if (!respuesta.IsSuccess || respuesta.Value is null)
        {
            ModelState.AddModelError(string.Empty, respuesta.MensajeGeneral ?? "Usuario o contraseña incorrectos.");
            return View(input);
        }

        var sesion = respuesta.Value;
        var identidad = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, sesion.UsuarioId.ToString()),
                new Claim(ClaimTypes.Name, sesion.NombreUsuario),
                new Claim(ClaimTypes.Role, sesion.Rol),
                new Claim(TallerClaimTypes.JwtAccessToken, sesion.Token)
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties
            {
                ExpiresUtc = sesion.ExpiraEnUtc
            });

        return IrAlDestino(input.ReturnUrl);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Entrar));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SinPermiso() => StatusCode(StatusCodes.Status403Forbidden);

    private IActionResult IrAlDestino(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }
}
