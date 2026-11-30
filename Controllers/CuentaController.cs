using System.Security.Claims;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Controllers;

public sealed class CuentaController(ApplicationDbContext db, IPasswordHasher<Usuario> hasher) : Controller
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
    public async Task<IActionResult> Entrar(LoginInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var nombre = input.NombreUsuario.Trim();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombre);
        var resultado = usuario is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, input.Password);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
            return View(input);
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, input.Password);
            await db.SaveChangesAsync();
        }

        var identidad = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
             new Claim(ClaimTypes.Name, usuario.NombreUsuario),
             new Claim(ClaimTypes.Role, usuario.Rol)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad));
        return IrAlDestino(input.ReturnUrl);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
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
