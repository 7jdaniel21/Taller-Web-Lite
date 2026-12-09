using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/ordenes")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class OrdenesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<IReadOnlyList<OrdenResumenDto>>> ListarResumen(CancellationToken ct = default)
    {
        var ordenes = await db.OrdenesTrabajo
            .AsNoTracking()
            .OrderByDescending(o => o.OrdenId)
            .Select(o => new OrdenResumenDto
            {
                OrdenId = o.OrdenId,
                Descripcion = "Orden #" + o.OrdenId + " · " + o.Vehiculo.Placa + " — " + o.Servicio
            })
            .ToListAsync(ct);

        return Ok(ordenes);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrdenListadoDto>>> Listar(
        [FromQuery] string? estado = null,
        [FromQuery] int? mecanicoId = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.OrdenesTrabajo.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoTrim = estado.Trim();
            consulta = consulta.Where(o => o.Estado == estadoTrim);
        }

        if (mecanicoId.HasValue)
        {
            consulta = consulta.Where(o => o.MecanicoId == mecanicoId.Value);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            var tPlaca = termino.ToUpperInvariant();
            var limpio = termino.TrimStart('#');
            var esNumero = int.TryParse(limpio, out var numero);

            consulta = consulta.Where(o =>
                (esNumero && o.OrdenId == numero) ||
                o.Servicio.Contains(t) ||
                o.Estado.Contains(t) ||
                o.Vehiculo.Placa.Contains(tPlaca) ||
                o.Vehiculo.Marca.Contains(t) ||
                o.Vehiculo.Modelo.Contains(t) ||
                o.Vehiculo.Cliente.Nombre.Contains(t) ||
                o.Mecanico.Nombre.Contains(t));
        }

        var registros = await ProyectarListado(
                consulta.OrderByDescending(o => o.Fecha).ThenByDescending(o => o.OrdenId))
            .ToListAsync(ct);

        return Ok(registros);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrdenDetalleDto>> ObtenerDetalle(int id, CancellationToken ct)
    {
        var orden = await ProyectarListado(db.OrdenesTrabajo.AsNoTracking().Where(o => o.OrdenId == id))
            .FirstOrDefaultAsync(ct);

        if (orden is null)
            return NotFound();

        var servicios = await db.OrdenServicios
            .AsNoTracking()
            .Where(os => os.OrdenId == id)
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

        var facturaEmitida = await db.Facturas
            .AsNoTracking()
            .Where(f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida)
            .Select(f => new { f.FacturaId, f.NumeroFactura })
            .FirstOrDefaultAsync(ct);

        return Ok(new OrdenDetalleDto
        {
            Orden = orden,
            Servicios = servicios,
            TotalInspecciones = await db.Inspecciones.CountAsync(i => i.OrdenId == id, ct),
            TotalObservaciones = await db.ObservacionesOrden.CountAsync(o => o.OrdenId == id, ct),
            TotalCambiosEstado = await db.HistorialEstados.CountAsync(h => h.OrdenId == id, ct),
            FacturaEmitidaId = facturaEmitida?.FacturaId,
            NumeroFacturaEmitida = facturaEmitida?.NumeroFactura
        });
    }

    [HttpPost]
    public async Task<ActionResult<OrdenListadoDto>> Crear(OrdenUpsertDto input, CancellationToken ct)
    {
        if (!await ValidarReferenciasYEstado(input.VehiculoId, input.MecanicoId, input.Estado, ct))
            return ValidationProblem(ModelState);

        var estadoInicial = input.Estado.Trim();
        var entidad = new OrdenTrabajo
        {
            VehiculoId = input.VehiculoId,
            MecanicoId = input.MecanicoId,
            Fecha = DateTime.Now,
            Servicio = input.Servicio.Trim(),
            Costo = Math.Round(input.Costo, 2, MidpointRounding.AwayFromZero),
            Estado = estadoInicial
        };

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        db.OrdenesTrabajo.Add(entidad);
        if (!await GuardarAsignacion(ct))
            return ValidationProblem(ModelState);

        if (!string.Equals(estadoInicial, OrdenTrabajo.EstadoPendiente, StringComparison.Ordinal))
        {
            db.HistorialEstados.Add(new HistorialEstado
            {
                OrdenId = entidad.OrdenId,
                EstadoAnterior = OrdenTrabajo.EstadoPendiente,
                EstadoNuevo = estadoInicial,
                FechaCambio = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(input.ObservacionEstado)
                    ? "Estado asignado al crear la orden de trabajo."
                    : input.ObservacionEstado.Trim()
            });
            await db.SaveChangesAsync(ct);
        }

        await transaccion.CommitAsync(ct);

        var creado = await ProyectarListado(db.OrdenesTrabajo.AsNoTracking().Where(o => o.OrdenId == entidad.OrdenId))
            .FirstAsync(ct);

        return CreatedAtAction(nameof(ObtenerDetalle), new { id = entidad.OrdenId }, creado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrdenListadoDto>> Editar(int id, OrdenUpsertDto input, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        if (!await ValidarReferenciasYEstado(input.VehiculoId, input.MecanicoId, input.Estado, ct))
            return ValidationProblem(ModelState);

        var estadoNuevo = input.Estado.Trim();
        var tieneFacturaEmitida = await db.Facturas.AnyAsync(
            f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida, ct);

        if (tieneFacturaEmitida && !string.Equals(estadoNuevo, OrdenTrabajo.EstadoFinalizada, StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                nameof(input.Estado),
                "No se puede reabrir una orden que ya posee una factura emitida activa.");
            return ValidationProblem(ModelState);
        }

        var cantidadServicios = await db.OrdenServicios.CountAsync(os => os.OrdenId == id, ct);
        var costoActualizado = cantidadServicios > 0
            ? await db.OrdenServicios.Where(os => os.OrdenId == id).SumAsync(os => os.CostoEstimado, ct)
            : Math.Round(input.Costo, 2, MidpointRounding.AwayFromZero);

        var estadoAnterior = orden.Estado;
        var cambioEstado = !string.Equals(estadoAnterior, estadoNuevo, StringComparison.Ordinal);

        orden.VehiculoId = input.VehiculoId;
        orden.MecanicoId = input.MecanicoId;
        orden.Servicio = input.Servicio.Trim();
        orden.Costo = costoActualizado;
        orden.Estado = estadoNuevo;

        if (cambioEstado)
        {
            db.HistorialEstados.Add(new HistorialEstado
            {
                OrdenId = id,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                FechaCambio = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(input.ObservacionEstado)
                    ? "Actualización de estado desde edición de orden."
                    : input.ObservacionEstado.Trim()
            });
        }

        try
        {
            if (!await GuardarAsignacion(ct))
                return ValidationProblem(ModelState);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        var actualizado = await ProyectarListado(db.OrdenesTrabajo.AsNoTracking().Where(o => o.OrdenId == id))
            .FirstAsync(ct);

        return Ok(actualizado);
    }

    [HttpPost("{id:int}/estado")]
    public async Task<ActionResult<OrdenListadoDto>> CambiarEstado(int id, CambiarEstadoOrdenDto input, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        var estadoNuevo = input.EstadoNuevo.Trim();
        if (!OrdenTrabajo.EstadosPermitidos.Contains(estadoNuevo))
        {
            ModelState.AddModelError(nameof(input.EstadoNuevo), "Selecciona un estado válido (Pendiente, En proceso o Finalizada).");
            return ValidationProblem(ModelState);
        }

        var tieneFacturaEmitida = await db.Facturas.AnyAsync(
            f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida, ct);

        if (tieneFacturaEmitida && !string.Equals(estadoNuevo, OrdenTrabajo.EstadoFinalizada, StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                nameof(input.EstadoNuevo),
                "No se puede cambiar el estado de una orden que ya tiene una factura emitida activa.");
            return ValidationProblem(ModelState);
        }

        if (!string.Equals(orden.Estado, estadoNuevo, StringComparison.Ordinal))
        {
            var estadoAnterior = orden.Estado;
            orden.Estado = estadoNuevo;
            db.HistorialEstados.Add(new HistorialEstado
            {
                OrdenId = id,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                FechaCambio = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(input.Observacion)
                    ? null
                    : input.Observacion.Trim()
            });
            await db.SaveChangesAsync(ct);
        }

        var resultado = await ProyectarListado(db.OrdenesTrabajo.AsNoTracking().Where(o => o.OrdenId == id))
            .FirstAsync(ct);

        return Ok(resultado);
    }

    [HttpPost("{id:int}/servicios")]
    public async Task<ActionResult<OrdenDetalleDto>> AgregarServicio(int id, OrdenServicioCreateDto input, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        if (await db.Facturas.AnyAsync(f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida, ct))
        {
            ModelState.AddModelError(string.Empty, "No se pueden agregar servicios a una orden con factura emitida activa.");
            return ValidationProblem(ModelState);
        }

        if (!await db.Servicios.AnyAsync(s => s.ServicioId == input.ServicioId, ct))
        {
            ModelState.AddModelError(nameof(input.ServicioId), "Selecciona un servicio válido del catálogo.");
            return ValidationProblem(ModelState);
        }

        var nuevoRenglon = new OrdenServicio
        {
            OrdenId = id,
            ServicioId = input.ServicioId,
            Detalle = string.IsNullOrWhiteSpace(input.Detalle) ? null : input.Detalle.Trim(),
            CostoEstimado = Math.Round(input.CostoEstimado, 2, MidpointRounding.AwayFromZero)
        };

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        db.OrdenServicios.Add(nuevoRenglon);
        await db.SaveChangesAsync(ct);

        orden.Costo = await db.OrdenServicios
            .Where(os => os.OrdenId == id)
            .SumAsync(os => os.CostoEstimado, ct);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        return await ObtenerDetalle(id, ct);
    }

    [HttpDelete("{id:int}/servicios/{ordenServicioId:int}")]
    public async Task<IActionResult> QuitarServicio(int id, int ordenServicioId, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        if (await db.Facturas.AnyAsync(f => f.OrdenId == id && f.Estado == Factura.EstadoEmitida, ct))
        {
            ModelState.AddModelError(string.Empty, "No se pueden retirar servicios de una orden con factura emitida activa.");
            return ValidationProblem(ModelState);
        }

        var renglon = await db.OrdenServicios
            .FirstOrDefaultAsync(os => os.OrdenServicioId == ordenServicioId && os.OrdenId == id, ct);

        if (renglon is null)
            return NotFound();

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        db.OrdenServicios.Remove(renglon);
        await db.SaveChangesAsync(ct);

        var sumaRestante = await db.OrdenServicios
            .Where(os => os.OrdenId == id)
            .SumAsync(os => (decimal?)os.CostoEstimado, ct) ?? 0m;

        orden.Costo = sumaRestante;
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.FindAsync([id], ct);
        if (orden is null)
            return NotFound();

        db.OrdenesTrabajo.Remove(orden);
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
                "No se puede eliminar una orden que ya registra historial de estados, inspecciones, observaciones o facturas.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    private async Task<bool> ValidarReferenciasYEstado(int vehiculoId, int mecanicoId, string estado, CancellationToken ct)
    {
        if (!await db.Vehiculos.AnyAsync(v => v.VehiculoId == vehiculoId, ct))
            ModelState.AddModelError(nameof(OrdenUpsertDto.VehiculoId), "Selecciona un vehículo registrado.");

        if (!await db.Mecanicos.AnyAsync(m => m.MecanicoId == mecanicoId, ct))
            ModelState.AddModelError(nameof(OrdenUpsertDto.MecanicoId), "Selecciona un mecánico registrado.");

        if (!OrdenTrabajo.EstadosPermitidos.Contains(estado.Trim()))
            ModelState.AddModelError(nameof(OrdenUpsertDto.Estado), "Selecciona un estado válido (Pendiente, En proceso o Finalizada).");

        return ModelState.IsValid;
    }

    private async Task<bool> GuardarAsignacion(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 } sql)
        {
            // La referencia puede eliminarse entre la validación y el guardado.
            if (sql.Message.Contains("FK_OrdenesTrabajo_Vehiculos_VehiculoId", StringComparison.Ordinal))
                ModelState.AddModelError(nameof(OrdenUpsertDto.VehiculoId), "Selecciona un vehículo registrado.");
            else if (sql.Message.Contains("FK_OrdenesTrabajo_Mecanicos_MecanicoId", StringComparison.Ordinal))
                ModelState.AddModelError(nameof(OrdenUpsertDto.MecanicoId), "Selecciona un mecánico registrado.");
            else
                throw;

            return false;
        }
    }

    private static IQueryable<OrdenListadoDto> ProyectarListado(IQueryable<OrdenTrabajo> consulta) =>
        consulta.Select(o => new OrdenListadoDto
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
        });
}
