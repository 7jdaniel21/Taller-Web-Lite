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
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto input)
    {
        var nombre = input.NombreUsuario.Trim();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombre);
        var resultado = usuario is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, input.Password);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            return Problem(
                title: "Usuario o contraseña incorrectos.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, input.Password);
            await db.SaveChangesAsync();
        }

        var jwtKey = configuration["Jwt:Key"]!;
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "AutoTallerLite.Api";
        var jwtAudience = configuration["Jwt:Audience"] ?? "AutoTallerLite.Web";
        var horas = configuration.GetValue("Jwt:ExpirationHours", 8);
        var expiraEnUtc = DateTime.UtcNow.AddHours(horas);

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.Role, usuario.Rol)
        ];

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
            Rol = usuario.Rol
        });
    }
}

