using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController(
    ApplicationDbContext db,
    IPasswordHasher<Usuario> hasher,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto input, CancellationToken ct)
    {
        var nombre = input.NombreUsuario.Trim();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombre, ct);
        var resultado = usuario is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, input.Password);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            return Problem(
                title: "Usuario o contraseña incorrectos.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!usuario.Activo)
        {
            return Problem(
                title: "Tu cuenta está desactivada. Contacta al administrador del taller.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, input.Password);
            await db.SaveChangesAsync(ct);
        }

        var jwtKey = configuration["Jwt:Key"]!;
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "AutoTallerLite.Api";
        var jwtAudience = configuration["Jwt:Audience"] ?? "AutoTallerLite.Web";
        var horas = configuration.GetValue("Jwt:ExpirationHours", 8);
        var expiraEnUtc = DateTime.UtcNow.AddHours(horas);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.Role, usuario.Rol)
        };

        if (usuario.ClienteId.HasValue)
            claims.Add(new Claim("cliente_id", usuario.ClienteId.Value.ToString()));

        if (usuario.MecanicoId.HasValue)
            claims.Add(new Claim("mecanico_id", usuario.MecanicoId.Value.ToString()));

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: expiraEnUtc,
            signingCredentials: credenciales);

        return Ok(new LoginResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiraEnUtc = expiraEnUtc,
            UsuarioId = usuario.UsuarioId,
            NombreUsuario = usuario.NombreUsuario,
            Rol = usuario.Rol,
            ClienteId = usuario.ClienteId,
            MecanicoId = usuario.MecanicoId
        });
    }

    [HttpPost("cambiar-password")]
    [Authorize]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordRequestDto input, CancellationToken ct)
    {
        var idTexto = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idTexto, out var usuarioId))
            return Unauthorized();

        var usuario = await db.Usuarios.FindAsync([usuarioId], ct);
        if (usuario is null)
            return Unauthorized();

        var verificacionActual = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, input.PasswordActual);
        if (verificacionActual == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(input.PasswordActual), "La contraseña actual no es correcta.");
            return ValidationProblem(ModelState);
        }

        var esIgual = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, input.PasswordNueva);
        if (esIgual != PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(input.PasswordNueva), "La nueva contraseña debe ser diferente a la actual.");
            return ValidationProblem(ModelState);
        }

        usuario.PasswordHash = hasher.HashPassword(usuario, input.PasswordNueva);
        await db.SaveChangesAsync(ct);

        return NoContent();
    }
}
