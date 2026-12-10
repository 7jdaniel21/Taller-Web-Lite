using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<HealthResponseDto>> VerificarEstado(CancellationToken ct)
    {
        var conectada = false;
        try
        {
            conectada = await db.Database.CanConnectAsync(ct);
        }
        catch
        {
            conectada = false;
        }

        var respuesta = new HealthResponseDto
        {
            Estado = conectada ? "Saludable" : "Degradado",
            Servicio = "AutoTallerLite.Api",
            BaseDatosConectada = conectada,
            FechaUtc = DateTime.UtcNow
        };

        return conectada
            ? Ok(respuesta)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, respuesta);
    }
}

