using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

internal static class CaiNumeracionHelper
{
    public static string ExtraerCodigoTipoDocumento(string tipoDocumento)
    {
        var digitos = new string((tipoDocumento ?? string.Empty).Trim().TakeWhile(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(digitos))
            return "01";

        return digitos.Length >= 2 ? digitos[..2] : digitos.PadLeft(2, '0');
    }

    public static string ConstruirPrefijo(CAI cai) =>
        $"{cai.Establecimiento.Trim()}-{cai.PuntoEmision.Trim()}-{ExtraerCodigoTipoDocumento(cai.TipoDocumento)}";

    public static bool IntentarLeerRangos(
        CAI cai,
        out long inicial,
        out long final,
        out long actual,
        out int ancho)
    {
        var okIni = long.TryParse(cai.RangoInicial.Trim(), out inicial);
        var okFin = long.TryParse(cai.RangoFinal.Trim(), out final);
        var okAct = long.TryParse(cai.CorrelativoActual.Trim(), out actual);
        ancho = Math.Max(8, Math.Max(cai.RangoInicial.Trim().Length, cai.RangoFinal.Trim().Length));
        return okIni && okFin && okAct && inicial > 0 && final >= inicial;
    }

    public static string FormatearRangoAutorizado(CAI cai)
    {
        var prefijo = ConstruirPrefijo(cai);
        if (!IntentarLeerRangos(cai, out var ini, out var fin, out _, out var ancho))
            return $"{prefijo}-{cai.RangoInicial} al {prefijo}-{cai.RangoFinal}";

        return $"{prefijo}-{ini.ToString().PadLeft(ancho, '0')} al {prefijo}-{fin.ToString().PadLeft(ancho, '0')}";
    }

    public static CaiResumenDto MapearResumen(CAI cai, int facturasEmitidas, DateTime hoy)
    {
        var prefijo = ConstruirPrefijo(cai);
        var rangosValidos = IntentarLeerRangos(cai, out var inicial, out var final, out var actual, out var ancho);
        var vencido = cai.FechaLimiteEmision.Date < hoy.Date;
        var agotadoPorNumero = !rangosValidos || actual > final || cai.Estado == CAI.EstadoAgotado;
        var disponibles = rangosValidos && !agotadoPorNumero && actual >= inicial
            ? final - actual + 1
            : 0L;

        var proximoNumero = rangosValidos && !agotadoPorNumero
            ? $"{prefijo}-{actual.ToString().PadLeft(ancho, '0')}"
            : "Rango agotado";

        var vigente = cai.Estado == CAI.EstadoActivo && !vencido && disponibles > 0 && actual >= inicial;

        return new CaiResumenDto
        {
            CAIId = cai.CAIId,
            CodigoCAI = cai.CodigoCAI,
            TipoDocumento = cai.TipoDocumento,
            Establecimiento = cai.Establecimiento,
            PuntoEmision = cai.PuntoEmision,
            PrefijoNumeracion = prefijo,
            RangoInicial = rangosValidos ? inicial.ToString().PadLeft(ancho, '0') : cai.RangoInicial,
            RangoFinal = rangosValidos ? final.ToString().PadLeft(ancho, '0') : cai.RangoFinal,
            FechaLimiteEmision = cai.FechaLimiteEmision,
            CorrelativoActual = rangosValidos ? actual.ToString().PadLeft(ancho, '0') : cai.CorrelativoActual,
            ProximoNumeroFactura = proximoNumero,
            CorrelativosDisponibles = disponibles,
            FacturasEmitidas = facturasEmitidas,
            Estado = cai.Estado,
            EstaVencido = vencido,
            VigenteParaEmision = vigente
        };
    }
}

[ApiController]
[Route("api/cai")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class CaiApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CaiResumenDto>>> Listar(
        [FromQuery] string? estado = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.CAIs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoTrim = estado.Trim();
            consulta = consulta.Where(c => c.Estado == estadoTrim);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            consulta = consulta.Where(c =>
                c.CodigoCAI.Contains(t) ||
                c.Establecimiento.Contains(t) ||
                c.PuntoEmision.Contains(t) ||
                c.TipoDocumento.Contains(t) ||
                c.RangoInicial.Contains(t) ||
                c.RangoFinal.Contains(t) ||
                c.Estado.Contains(t));
        }

        var registros = await consulta
            .OrderByDescending(c => c.Estado == CAI.EstadoActivo)
            .ThenByDescending(c => c.FechaLimiteEmision)
            .Select(c => new
            {
                Entidad = c,
                FacturasCount = c.Facturas.Count
            })
            .ToListAsync(ct);

        var hoy = DateTime.Today;
        var resultado = registros
            .Select(r => CaiNumeracionHelper.MapearResumen(r.Entidad, r.FacturasCount, hoy))
            .ToList();

        return Ok(resultado);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CAI>> ObtenerPorId(int id, CancellationToken ct)
    {
        var registro = await db.CAIs.AsNoTracking().FirstOrDefaultAsync(c => c.CAIId == id, ct);
        return registro is null ? NotFound() : Ok(registro);
    }

    [HttpPost]
    public async Task<ActionResult<CaiResumenDto>> Crear(CaiUpsertDto input, CancellationToken ct)
    {
        if (!await ValidarCai(input, null, ct))
            return ValidationProblem(ModelState);

        var entidad = new CAI();
        AplicarDatos(entidad, input);
        db.CAIs.Add(entidad);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(input.CodigoCAI), "Este código CAI ya se encuentra registrado.");
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new { id = entidad.CAIId },
            CaiNumeracionHelper.MapearResumen(entidad, 0, DateTime.Today));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CaiResumenDto>> Editar(int id, CaiUpsertDto input, CancellationToken ct)
    {
        var entidad = await db.CAIs.FindAsync([id], ct);
        if (entidad is null)
            return NotFound();

        if (!await ValidarCai(input, id, ct))
            return ValidationProblem(ModelState);

        var facturasEmitidas = await db.Facturas.CountAsync(f => f.CAIId == id, ct);
        if (facturasEmitidas > 0)
        {
            var codNuevo = input.CodigoCAI.Trim().ToUpperInvariant();
            if (!string.Equals(entidad.CodigoCAI, codNuevo, StringComparison.OrdinalIgnoreCase) ||
                entidad.Establecimiento != input.Establecimiento.Trim() ||
                entidad.PuntoEmision != input.PuntoEmision.Trim())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se puede alterar el código CAI, establecimiento o punto de emisión porque ya existen facturas emitidas con esta autorización.");
                return ValidationProblem(ModelState);
            }
        }

        AplicarDatos(entidad, input);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(input.CodigoCAI), "Este código CAI ya se encuentra registrado.");
            return ValidationProblem(ModelState);
        }

        return Ok(CaiNumeracionHelper.MapearResumen(entidad, facturasEmitidas, DateTime.Today));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await db.CAIs.FindAsync([id], ct);
        if (entidad is null)
            return NotFound();

        db.CAIs.Remove(entidad);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(
                string.Empty,
                "No se puede eliminar una autorización CAI que ya respalda facturas emitidas.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    private async Task<bool> ValidarCai(CaiUpsertDto input, int? idActual, CancellationToken ct)
    {
        var codigo = input.CodigoCAI.Trim().ToUpperInvariant();
        if (await db.CAIs.AnyAsync(c => c.CodigoCAI == codigo && c.CAIId != idActual, ct))
            ModelState.AddModelError(nameof(input.CodigoCAI), "Este código CAI ya se encuentra registrado.");

        if (!CAI.EstadosPermitidos.Contains(input.Estado.Trim()))
            ModelState.AddModelError(nameof(input.Estado), "Selecciona un estado válido (Activo, Inactivo o Agotado).");

        var okIni = long.TryParse(input.RangoInicial.Trim(), out var ini);
        var okFin = long.TryParse(input.RangoFinal.Trim(), out var fin);
        var okAct = long.TryParse(input.CorrelativoActual.Trim(), out var act);

        if (!okIni || ini <= 0)
            ModelState.AddModelError(nameof(input.RangoInicial), "El rango inicial debe ser un número mayor a cero.");

        if (!okFin || fin <= 0)
            ModelState.AddModelError(nameof(input.RangoFinal), "El rango final debe ser un número mayor a cero.");

        if (okIni && okFin && fin < ini)
            ModelState.AddModelError(nameof(input.RangoFinal), "El rango final debe ser mayor o igual al rango inicial.");

        if (okIni && okFin && okAct)
        {
            var maxPermitido = input.Estado.Trim() == CAI.EstadoAgotado ? fin + 1 : fin;
            if (act < ini || act > maxPermitido)
            {
                ModelState.AddModelError(
                    nameof(input.CorrelativoActual),
                    "El próximo correlativo debe ubicarse dentro del rango autorizado.");
            }
        }

        return ModelState.IsValid;
    }

    private static void AplicarDatos(CAI entidad, CaiUpsertDto input)
    {
        entidad.CodigoCAI = input.CodigoCAI.Trim().ToUpperInvariant();
        entidad.TipoDocumento = CaiNumeracionHelper.ExtraerCodigoTipoDocumento(input.TipoDocumento);
        entidad.Establecimiento = input.Establecimiento.Trim().PadLeft(3, '0');
        entidad.PuntoEmision = input.PuntoEmision.Trim().PadLeft(3, '0');
        entidad.RangoInicial = long.Parse(input.RangoInicial.Trim()).ToString().PadLeft(8, '0');
        entidad.RangoFinal = long.Parse(input.RangoFinal.Trim()).ToString().PadLeft(8, '0');
        entidad.CorrelativoActual = long.Parse(input.CorrelativoActual.Trim()).ToString().PadLeft(8, '0');
        entidad.FechaLimiteEmision = input.FechaLimiteEmision.Date;
        entidad.Estado = input.Estado.Trim();
    }
}

