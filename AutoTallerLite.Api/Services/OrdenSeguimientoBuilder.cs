using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Services;

public sealed class OrdenSeguimientoBuilder(ApplicationDbContext db)
{
    public async Task<OrdenDetalleDto?> ConstruirDetalleOrdenAsync(int ordenId, CancellationToken ct = default)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Where(o => o.OrdenId == ordenId)
            .Select(o => new OrdenListadoDto
            {
                OrdenId = o.OrdenId,
                Fecha = o.Fecha,
                VehiculoId = o.VehiculoId,
                VehiculoPlaca = o.Vehiculo.Placa,
                VehiculoDescripcion = o.Vehiculo.Marca + " " + o.Vehiculo.Modelo + " (" + o.Vehiculo.Anio + ")",
                ClienteId = o.Vehiculo.ClienteId,
                ClienteNombre = o.Vehiculo.Cliente.Nombre,
                MecanicoId = o.MecanicoId,
                MecanicoNombre = o.Mecanico.Nombre,
                Servicio = o.Servicio,
                Costo = o.Costo,
                Estado = o.Estado,
                CantidadServicios = o.OrdenServicios.Count,
                FacturaEmitidaId = o.Facturas
                    .Where(f => f.Estado == Factura.EstadoEmitida)
                    .Select(f => (int?)f.FacturaId)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        if (orden is null)
            return null;

        var servicios = await db.OrdenServicios
            .AsNoTracking()
            .Where(os => os.OrdenId == ordenId)
            .OrderBy(os => os.OrdenServicioId)
            .Select(os => new OrdenServicioItemDto
            {
                OrdenServicioId = os.OrdenServicioId,
                ServicioId = os.ServicioId,
                ServicioNombre = os.Servicio.Nombre,
                Detalle = os.Detalle,
                CostoEstimado = os.CostoEstimado
            })
            .ToListAsync(ct);

        var historial = await db.HistorialEstados
            .AsNoTracking()
            .Where(h => h.OrdenId == ordenId)
            .OrderBy(h => h.FechaCambio)
            .ThenBy(h => h.HistorialId)
            .Select(h => new HistorialEstadoItemDto
            {
                HistorialId = h.HistorialId,
                OrdenId = h.OrdenId,
                EstadoAnterior = h.EstadoAnterior,
                EstadoNuevo = h.EstadoNuevo,
                FechaCambio = h.FechaCambio,
                Observacion = h.Observacion
            })
            .ToListAsync(ct);

        var inspecciones = await db.Inspecciones
            .AsNoTracking()
            .Where(i => i.OrdenId == ordenId)
            .OrderByDescending(i => i.Fecha)
            .Select(i => new InspeccionResumenItemDto
            {
                InspeccionId = i.InspeccionId,
                OrdenId = i.OrdenId,
                Fecha = i.Fecha,
                Kilometraje = i.Kilometraje,
                CondicionGeneral = i.CondicionGeneral,
                TotalEvidencias = i.Evidencias.Count
            })
            .ToListAsync(ct);

        var observaciones = await db.ObservacionesOrden
            .AsNoTracking()
            .Where(o => o.OrdenId == ordenId)
            .OrderByDescending(o => o.Fecha)
            .Select(o => new ObservacionResumenItemDto
            {
                ObservacionId = o.ObservacionId,
                OrdenId = o.OrdenId,
                Fecha = o.Fecha,
                Descripcion = o.Descripcion
            })
            .ToListAsync(ct);

        var evidenciasRaw = await db.EvidenciasInspeccion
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

        var evidencias = evidenciasRaw
            .Select(e => MapearEvidencia(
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

        var facturaEmitida = await db.Facturas
            .AsNoTracking()
            .Where(f => f.OrdenId == ordenId && f.Estado == Factura.EstadoEmitida)
            .Select(f => new { f.FacturaId, f.NumeroFactura, f.FechaEmision, f.Total })
            .FirstOrDefaultAsync(ct);

        var timeline = new List<TimelineEventoDto>
        {
            new()
            {
                Tipo = "Creacion",
                Titulo = $"Orden #{orden.OrdenId} recibida en taller",
                Descripcion = $"Vehículo {orden.VehiculoPlaca} asignado al mecánico {orden.MecanicoNombre}. Diagnóstico inicial: {orden.Servicio}",
                Fecha = orden.Fecha,
                EstadoNuevo = OrdenTrabajo.EstadoPendiente,
                Autor = "Recepción"
            }
        };

        foreach (var h in historial)
        {
            timeline.Add(new TimelineEventoDto
            {
                Tipo = "Estado",
                Titulo = $"Estado actualizado a \"{h.EstadoNuevo}\"",
                Descripcion = string.IsNullOrWhiteSpace(h.Observacion)
                    ? $"Transición de {h.EstadoAnterior} a {h.EstadoNuevo}."
                    : h.Observacion,
                Fecha = h.FechaCambio,
                EstadoAnterior = h.EstadoAnterior,
                EstadoNuevo = h.EstadoNuevo
            });
        }

        foreach (var i in inspecciones)
        {
            timeline.Add(new TimelineEventoDto
            {
                Tipo = "Inspeccion",
                Titulo = $"Inspección técnica #{i.InspeccionId} ({i.Kilometraje:N0} km)",
                Descripcion = i.CondicionGeneral,
                Fecha = i.Fecha,
                InspeccionId = i.InspeccionId
            });
        }

        foreach (var obs in observaciones)
        {
            timeline.Add(new TimelineEventoDto
            {
                Tipo = "Observacion",
                Titulo = "Nota técnica del taller",
                Descripcion = obs.Descripcion,
                Fecha = obs.Fecha
            });
        }

        foreach (var ev in evidencias)
        {
            var nombre = string.IsNullOrWhiteSpace(ev.NombreOriginal)
                ? Path.GetFileName(ev.RutaArchivo)
                : ev.NombreOriginal;
            timeline.Add(new TimelineEventoDto
            {
                Tipo = "Evidencia",
                Titulo = $"Evidencia adjuntada ({ev.Etapa})",
                Descripcion = string.IsNullOrWhiteSpace(ev.Descripcion)
                    ? nombre
                    : $"{ev.Descripcion} — {nombre}",
                Fecha = ev.FechaRegistro,
                Etapa = ev.Etapa,
                Autor = ev.SubidoPorNombre is not null
                    ? $"{ev.SubidoPorNombre} ({Usuario.ObtenerEtiquetaRol(ev.SubidoPorRol)})"
                    : "Taller",
                EvidenciaId = ev.EvidenciaId,
                InspeccionId = ev.InspeccionId
            });
        }

        if (facturaEmitida is not null)
        {
            timeline.Add(new TimelineEventoDto
            {
                Tipo = "Factura",
                Titulo = $"Factura emitida ({facturaEmitida.NumeroFactura})",
                Descripcion = $"Comprobante generado por L {facturaEmitida.Total:N2}. Vehículo listo para entrega.",
                Fecha = facturaEmitida.FechaEmision,
                FacturaId = facturaEmitida.FacturaId
            });
        }

        var timelineOrdenado = timeline
            .OrderByDescending(t => t.Fecha)
            .ToList();

        return new OrdenDetalleDto
        {
            Orden = orden,
            Servicios = servicios,
            HistorialEstados = historial,
            Evidencias = evidencias,
            Timeline = timelineOrdenado,
            Inspecciones = inspecciones,
            Observaciones = observaciones,
            TotalInspecciones = inspecciones.Count,
            TotalObservaciones = observaciones.Count,
            TotalCambiosEstado = historial.Count,
            TotalEvidencias = evidencias.Count,
            FacturaEmitidaId = facturaEmitida?.FacturaId,
            NumeroFacturaEmitida = facturaEmitida?.NumeroFactura
        };
    }

    public static EvidenciaItemDto MapearEvidencia(
        int evidenciaId,
        int? ordenId,
        int? inspeccionId,
        string rutaArchivo,
        string? nombreOriginal,
        string? descripcion,
        string? etapa,
        string? tipoContenido,
        string? proveedorAlmacenamiento,
        string? subidoPorNombre,
        string? subidoPorRol,
        DateTime fechaRegistro)
    {
        var ext = Path.GetExtension(nombreOriginal ?? rutaArchivo).ToLowerInvariant();
        var esImagen = ext is ".jpg" or ".jpeg" or ".png" or ".webp" ||
                       (tipoContenido?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false);
        var esPdf = ext == ".pdf" ||
                    string.Equals(tipoContenido, "application/pdf", StringComparison.OrdinalIgnoreCase);
        var esExterno = rutaArchivo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        rutaArchivo.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        return new EvidenciaItemDto
        {
            EvidenciaId = evidenciaId,
            OrdenId = ordenId,
            InspeccionId = inspeccionId,
            RutaArchivo = rutaArchivo,
            NombreOriginal = nombreOriginal,
            Descripcion = descripcion,
            Etapa = string.IsNullOrWhiteSpace(etapa) ? EvidenciaInspeccion.EtapaEnProceso : etapa,
            TipoContenido = tipoContenido,
            ProveedorAlmacenamiento = string.IsNullOrWhiteSpace(proveedorAlmacenamiento)
                ? EvidenciaInspeccion.ProveedorLocal
                : proveedorAlmacenamiento,
            SubidoPorNombre = subidoPorNombre,
            SubidoPorRol = subidoPorRol,
            FechaRegistro = fechaRegistro,
            EsImagen = esImagen,
            EsPdf = esPdf,
            EsEnlaceExterno = esExterno
        };
    }

    public static int CalcularPorcentajeProgreso(string estado, bool tieneFactura) =>
        tieneFactura ? 100 : estado switch
        {
            OrdenTrabajo.EstadoFinalizada => 90,
            OrdenTrabajo.EstadoEnProceso => 55,
            _ => 20
        };
}

