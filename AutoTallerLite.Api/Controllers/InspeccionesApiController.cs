using System.Globalization;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/inspecciones")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class InspeccionesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Inspeccion>>> Listar(
        [FromQuery] int? ordenId = null,
        [FromQuery] string? q = null,
        [FromQuery] string? busqueda = null,
        CancellationToken ct = default)
    {
        var consulta = db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .AsQueryable();

        if (ordenId.HasValue)
        {
            consulta = consulta.Where(i => i.OrdenId == ordenId.Value);
        }

        var textoConsulta = !string.IsNullOrWhiteSpace(q) ? q : busqueda;
        foreach (var termino in ConsultaTexto.ObtenerTerminos(textoConsulta))
        {
            var t = termino;
            var limpio = termino.TrimStart('#').Replace(",", string.Empty).Replace(".", string.Empty);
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
                consulta = consulta.Where(i =>
                    (i.Fecha >= inicioDia && i.Fecha < finDia) ||
                    i.CondicionGeneral.Contains(t));
            }
            else if (limpio.Length > 0)
            {
                consulta = consulta.Where(i =>
                    i.CondicionGeneral.Contains(t) ||
                    (esNumero && i.OrdenId == numero) ||
                    i.Kilometraje.ToString().Contains(limpio));
            }
            else
            {
                consulta = consulta.Where(i => i.CondicionGeneral.Contains(t));
            }
        }

        var registros = await consulta
            .OrderByDescending(i => i.Fecha)
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Inspeccion>> ObtenerPorId(int id, CancellationToken ct)
    {
        var registro = await db.Inspecciones
            .AsNoTracking()
            .Include(i => i.OrdenTrabajo)
            .Include(i => i.Evidencias)
            .FirstOrDefaultAsync(i => i.InspeccionId == id, ct);

        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<Inspeccion>> Crear(InspeccionCreateDto input, CancellationToken ct)
    {
        var ordenExiste = await db.OrdenesTrabajo.AnyAsync(o => o.OrdenId == input.OrdenId, ct);
        if (!ordenExiste)
        {
            ModelState.AddModelError(nameof(input.OrdenId), "Debe seleccionar una orden de trabajo válida.");
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(input.CondicionGeneral))
        {
            ModelState.AddModelError(nameof(input.CondicionGeneral), "Debe ingresar la condición general del vehículo.");
            return ValidationProblem(ModelState);
        }

        var entidad = new Inspeccion
        {
            OrdenId = input.OrdenId,
            Kilometraje = input.Kilometraje,
            CondicionGeneral = input.CondicionGeneral.Trim(),
            Fecha = DateTime.Now
        };

        db.Inspecciones.Add(entidad);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.InspeccionId }, entidad);
    }
}
