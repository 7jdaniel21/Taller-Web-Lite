using System.Globalization;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/observaciones")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class ObservacionesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ObservacionOrden>>> Listar(
        [FromQuery] int? ordenId = null,
        [FromQuery] string? q = null,
        [FromQuery] string? busqueda = null,
        CancellationToken ct = default)
    {
        var consulta = db.ObservacionesOrden
            .AsNoTracking()
            .AsQueryable();

        if (ordenId.HasValue)
        {
            consulta = consulta.Where(o => o.OrdenId == ordenId.Value);
        }

        var textoConsulta = !string.IsNullOrWhiteSpace(q) ? q : busqueda;
        foreach (var termino in ConsultaTexto.ObtenerTerminos(textoConsulta))
        {
            var t = termino;
            var limpio = termino.TrimStart('#');
            var esNumero = int.TryParse(limpio, out var numero);
            var esFecha = DateTime.TryParseExact(
                t,
                ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fecha);

            if (esFecha)
            {
                var inicioDia = fecha.Date;
                var finDia = inicioDia.AddDays(1);
                consulta = consulta.Where(o =>
                    (o.Fecha >= inicioDia && o.Fecha < finDia) ||
                    o.Descripcion.Contains(t));
            }
            else
            {
                consulta = consulta.Where(o =>
                    o.Descripcion.Contains(t) ||
                    (esNumero && o.OrdenId == numero));
            }
        }

        var registros = await consulta
            .OrderByDescending(o => o.Fecha)
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ObservacionOrden>> ObtenerPorId(int id, CancellationToken ct)
    {
        var registro = await db.ObservacionesOrden
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.ObservacionId == id, ct);

        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<ObservacionOrden>> Crear(ObservacionCreateDto input, CancellationToken ct)
    {
        var existeOrden = await db.OrdenesTrabajo.AnyAsync(o => o.OrdenId == input.OrdenId, ct);
        if (!existeOrden)
        {
            ModelState.AddModelError(nameof(input.OrdenId), "Debe seleccionar una orden de trabajo válida.");
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(input.Descripcion))
        {
            ModelState.AddModelError(nameof(input.Descripcion), "Debe ingresar una observación.");
            return ValidationProblem(ModelState);
        }

        var entidad = new ObservacionOrden
        {
            OrdenId = input.OrdenId,
            Descripcion = input.Descripcion.Trim(),
            Fecha = DateTime.Now
        };

        db.ObservacionesOrden.Add(entidad);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.ObservacionId }, entidad);
    }
}
