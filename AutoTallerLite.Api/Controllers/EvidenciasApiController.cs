using System.Security.Claims;
using AutoTallerLite.Api.Services;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/evidencias")]
[Authorize]
public sealed class EvidenciasApiController(
    ApplicationDbContext db,
    IGestorDocumentalService gestor) : ControllerBase
{
    [HttpGet("estado-gestor")]
    [Authorize(Roles = $"{Usuario.RolAdministrador},{Usuario.RolMecanico}")]
    public async Task<ActionResult<EstadoGestorDocumentalDto>> ObtenerEstadoGestor(CancellationToken ct = default)
    {
        var estado = await gestor.ObtenerEstadoAsync(ct);
        return Ok(estado);
    }

    [HttpGet("orden/{ordenId:int}")]
    public async Task<ActionResult<IReadOnlyList<EvidenciaItemDto>>> ListarPorOrden(int ordenId, CancellationToken ct = default)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Where(o => o.OrdenId == ordenId)
            .Select(o => new { o.OrdenId, o.MecanicoId, o.Vehiculo.ClienteId })
            .FirstOrDefaultAsync(ct);

        if (orden is null)
            return NotFound();

        if (!TienePermisoLecturaOrden(orden.MecanicoId, orden.ClienteId))
            return Forbid();

        var evidencias = await db.EvidenciasInspeccion
            .AsNoTracking()
            .Where(e => e.OrdenId == ordenId || (e.Inspeccion != null && e.Inspeccion.OrdenId == ordenId))
            .OrderByDescending(e => e.FechaRegistro)
            .ThenByDescending(e => e.EvidenciaId)
            .Select(e => new
            {
                e.EvidenciaId,
                OrdenId = e.OrdenId ?? (e.Inspeccion != null ? (int?)e.Inspeccion.OrdenId : null),
                e.InspeccionId,
                e.RutaArchivo,
                e.NombreOriginal,
                e.Descripcion,
                e.Etapa,
                e.TipoContenido,
                e.ProveedorAlmacenamiento,
                SubidoPorNombre = e.SubidoPorUsuario != null ? e.SubidoPorUsuario.NombreUsuario : null,
                SubidoPorRol = e.SubidoPorUsuario != null ? e.SubidoPorUsuario.Rol : null,
                e.FechaRegistro
            })
            .ToListAsync(ct);

        var resultado = evidencias
            .Select(e => OrdenSeguimientoBuilder.MapearEvidencia(
                e.EvidenciaId,
                e.OrdenId,
                e.InspeccionId,
                e.RutaArchivo,
                e.NombreOriginal,
                e.Descripcion,
                e.Etapa,
                e.TipoContenido,
                e.ProveedorAlmacenamiento,
                e.SubidoPorNombre,
                e.SubidoPorRol,
                e.FechaRegistro))
            .ToList();

        return Ok(resultado);
    }

    [HttpPost("orden/{ordenId:int}/subir")]
    [Authorize(Roles = $"{Usuario.RolAdministrador},{Usuario.RolMecanico}")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<ActionResult<EvidenciaItemDto>> SubirParaOrden(
        int ordenId,
        [FromForm] IFormFile? archivo,
        [FromForm] string? rutaArchivo,
        [FromForm] string? descripcion,
        [FromForm] string? etapa,
        [FromForm] int? inspeccionId,
        CancellationToken ct = default)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Where(o => o.OrdenId == ordenId)
            .Select(o => new { o.OrdenId, o.MecanicoId })
            .FirstOrDefaultAsync(ct);

        if (orden is null)
            return NotFound();

        if (User.IsInRole(Usuario.RolMecanico))
        {
            var mecanicoId = ObtenerClaimInt("mecanico_id");
            if (!mecanicoId.HasValue || orden.MecanicoId != mecanicoId.Value)
                return Forbid();
        }

        if (inspeccionId.HasValue)
        {
            var inspeccionValida = await db.Inspecciones.AnyAsync(
                i => i.InspeccionId == inspeccionId.Value && i.OrdenId == ordenId, ct);
            if (!inspeccionValida)
            {
                ModelState.AddModelError(nameof(inspeccionId), "La inspección seleccionada no pertenece a esta orden.");
                return ValidationProblem(ModelState);
            }
        }

        if (!string.IsNullOrWhiteSpace(descripcion) && descripcion.Trim().Length > 250)
        {
            ModelState.AddModelError(nameof(descripcion), "La descripción no puede superar los 250 caracteres.");
            return ValidationProblem(ModelState);
        }

        var etapaNormalizada = EvidenciaInspeccion.EtapasPermitidas.Contains(etapa?.Trim() ?? string.Empty)
            ? etapa!.Trim()
            : inspeccionId.HasValue
                ? EvidenciaInspeccion.EtapaRecepcion
                : EvidenciaInspeccion.EtapaEnProceso;

        string rutaFinal;
        string? nombreOriginal = null;
        string? tipoContenido = null;
        string proveedor;

        if (archivo is { Length: > 0 })
        {
            var maxBytes = gestor.TamanoMaximoMb * 1024L * 1024L;
            if (archivo.Length > maxBytes)
            {
                ModelState.AddModelError(nameof(archivo), $"El archivo supera el tamaño máximo permitido de {gestor.TamanoMaximoMb} MB.");
                return ValidationProblem(ModelState);
            }

            if (!gestor.EsExtensionPermitida(archivo.FileName))
            {
                ModelState.AddModelError(nameof(archivo), "Formato no permitido. Usa imágenes JPG, PNG, WEBP o documentos PDF.");
                return ValidationProblem(ModelState);
            }

            await using var stream = archivo.OpenReadStream();
            var carga = await gestor.GuardarArchivoAsync(
                ordenId,
                inspeccionId,
                archivo.FileName,
                archivo.ContentType,
                stream,
                ct);

            rutaFinal = carga.RutaArchivo;
            nombreOriginal = carga.NombreOriginal;
            tipoContenido = carga.TipoContenido;
            proveedor = carga.ProveedorAlmacenamiento;
        }
        else if (!string.IsNullOrWhiteSpace(rutaArchivo))
        {
            rutaFinal = rutaArchivo.Trim();
            if (rutaFinal.Length > 500)
            {
                ModelState.AddModelError(nameof(rutaArchivo), "La ruta o URL no puede superar los 500 caracteres.");
                return ValidationProblem(ModelState);
            }
            nombreOriginal = Path.GetFileName(rutaFinal);
            tipoContenido = gestor.ResolverTipoContenido(nombreOriginal, null);
            proveedor = EvidenciaInspeccion.ProveedorReferencia;
        }
        else
        {
            ModelState.AddModelError(nameof(archivo), "Selecciona una fotografía/PDF o ingresa una ruta/URL de referencia.");
            return ValidationProblem(ModelState);
        }

        var usuarioId = ObtenerClaimInt(ClaimTypes.NameIdentifier);
        var entidad = new EvidenciaInspeccion
        {
            OrdenId = ordenId,
            InspeccionId = inspeccionId,
            RutaArchivo = rutaFinal,
            NombreOriginal = nombreOriginal,
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim(),
            Etapa = etapaNormalizada,
            TipoContenido = tipoContenido,
            ProveedorAlmacenamiento = proveedor,
            SubidoPorUsuarioId = usuarioId,
            FechaRegistro = DateTime.Now
        };

        db.EvidenciasInspeccion.Add(entidad);
        await db.SaveChangesAsync(ct);

        var dto = OrdenSeguimientoBuilder.MapearEvidencia(
            entidad.EvidenciaId,
            entidad.OrdenId,
            entidad.InspeccionId,
            entidad.RutaArchivo,
            entidad.NombreOriginal,
            entidad.Descripcion,
            entidad.Etapa,
            entidad.TipoContenido,
            entidad.ProveedorAlmacenamiento,
            User.Identity?.Name,
            User.FindFirstValue(ClaimTypes.Role),
            entidad.FechaRegistro);

        return CreatedAtAction(nameof(DescargarArchivo), new { evidenciaId = entidad.EvidenciaId }, dto);
    }

    [HttpGet("{evidenciaId:int}/archivo")]
    public async Task<IActionResult> DescargarArchivo(int evidenciaId, CancellationToken ct = default)
    {
        var evidencia = await db.EvidenciasInspeccion
            .AsNoTracking()
            .Where(e => e.EvidenciaId == evidenciaId)
            .Select(e => new
            {
                e.EvidenciaId,
                e.RutaArchivo,
                e.NombreOriginal,
                e.TipoContenido,
                e.ProveedorAlmacenamiento,
                MecanicoId = e.OrdenTrabajo != null
                    ? e.OrdenTrabajo.MecanicoId
                    : e.Inspeccion != null ? e.Inspeccion.OrdenTrabajo.MecanicoId : 0,
                ClienteId = e.OrdenTrabajo != null
                    ? e.OrdenTrabajo.Vehiculo.ClienteId
                    : e.Inspeccion != null ? e.Inspeccion.OrdenTrabajo.Vehiculo.ClienteId : 0
            })
            .FirstOrDefaultAsync(ct);

        if (evidencia is null)
            return NotFound();

        if (!TienePermisoLecturaOrden(evidencia.MecanicoId, evidencia.ClienteId))
            return Forbid();

        if (evidencia.RutaArchivo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            evidencia.RutaArchivo.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(evidencia.RutaArchivo);
        }

        var archivo = await gestor.ObtenerArchivoAsync(
            evidencia.RutaArchivo,
            evidencia.ProveedorAlmacenamiento,
            evidencia.NombreOriginal,
            evidencia.TipoContenido,
            ct);

        if (archivo is null)
            return NotFound();

        Response.Headers.ContentDisposition = $"inline; filename=\"{archivo.NombreArchivo.Replace("\"", string.Empty)}\"";
        return File(archivo.Contenido, archivo.TipoContenido);
    }

    [HttpDelete("{evidenciaId:int}")]
    [Authorize(Roles = $"{Usuario.RolAdministrador},{Usuario.RolMecanico}")]
    public async Task<IActionResult> Eliminar(int evidenciaId, CancellationToken ct = default)
    {
        var evidencia = await db.EvidenciasInspeccion
            .Include(e => e.OrdenTrabajo)
            .Include(e => e.Inspeccion)
                .ThenInclude(i => i!.OrdenTrabajo)
            .FirstOrDefaultAsync(e => e.EvidenciaId == evidenciaId, ct);

        if (evidencia is null)
            return NotFound();

        var orden = evidencia.OrdenTrabajo ?? evidencia.Inspeccion?.OrdenTrabajo;
        if (User.IsInRole(Usuario.RolMecanico))
        {
            var mecanicoId = ObtenerClaimInt("mecanico_id");
            if (orden is null || !mecanicoId.HasValue || orden.MecanicoId != mecanicoId.Value)
                return Forbid();
        }

        var ruta = evidencia.RutaArchivo;
        var proveedor = evidencia.ProveedorAlmacenamiento;

        db.EvidenciasInspeccion.Remove(evidencia);
        await db.SaveChangesAsync(ct);

        await gestor.EliminarArchivoAsync(ruta, proveedor, ct);
        return NoContent();
    }

    private bool TienePermisoLecturaOrden(int mecanicoIdOrden, int clienteIdOrden)
    {
        if (User.IsInRole(Usuario.RolAdministrador))
            return true;

        if (User.IsInRole(Usuario.RolMecanico))
        {
            var mecanicoId = ObtenerClaimInt("mecanico_id");
            return mecanicoId.HasValue && mecanicoId.Value == mecanicoIdOrden;
        }

        if (User.IsInRole(Usuario.RolCliente))
        {
            var clienteId = ObtenerClaimInt("cliente_id");
            return clienteId.HasValue && clienteId.Value == clienteIdOrden;
        }

        return false;
    }

    private int? ObtenerClaimInt(string tipo)
    {
        var raw = User.FindFirstValue(tipo);
        return int.TryParse(raw, out var valor) ? valor : null;
    }
}

