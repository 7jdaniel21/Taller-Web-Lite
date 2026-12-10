using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AutoTallerLite.ApiClients;

public sealed record ApiResult(
    bool IsSuccess,
    bool NotFound = false,
    bool Unauthorized = false,
    bool ServiceUnavailable = false,
    IReadOnlyDictionary<string, string[]>? Errores = null,
    string? MensajeGeneral = null)
{
    public const string MensajeApiNoDisponible =
        "No se pudo conectar con AutoTallerLite.Api. Verifica que el proyecto API esté en ejecución.";

    public static ApiResult Ok() => new(true);

    public static ApiResult Indisponible(string? mensaje = null) =>
        new(false, ServiceUnavailable: true, MensajeGeneral: mensaje ?? MensajeApiNoDisponible);

    public void AplicarErroresEn(ModelStateDictionary modelState)
    {
        if (Errores is not null && Errores.Count > 0)
        {
            foreach (var (campo, mensajes) in Errores)
            {
                foreach (var mensaje in mensajes)
                {
                    modelState.AddModelError(campo, mensaje);
                }
            }
            return;
        }

        modelState.AddModelError(string.Empty, MensajeGeneral ?? "No se pudo completar la solicitud con el servicio API.");
    }
}

public sealed record ApiResult<T>(
    bool IsSuccess,
    T? Value = default,
    bool NotFound = false,
    bool Unauthorized = false,
    bool ServiceUnavailable = false,
    IReadOnlyDictionary<string, string[]>? Errores = null,
    string? MensajeGeneral = null)
{
    public static ApiResult<T> Ok(T value) => new(true, value);

    public static ApiResult<T> Indisponible(string? mensaje = null) =>
        new(false, ServiceUnavailable: true, MensajeGeneral: mensaje ?? ApiResult.MensajeApiNoDisponible);

    public void AplicarErroresEn(ModelStateDictionary modelState)
    {
        if (Errores is not null && Errores.Count > 0)
        {
            foreach (var (campo, mensajes) in Errores)
            {
                foreach (var mensaje in mensajes)
                {
                    modelState.AddModelError(campo, mensaje);
                }
            }
            return;
        }

        modelState.AddModelError(string.Empty, MensajeGeneral ?? "No se pudo completar la solicitud con el servicio API.");
    }
}

public sealed class TallerApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Autenticación y cuenta
    public Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<LoginRequestDto, LoginResponseDto>(HttpMethod.Post, "api/auth/login", input, ct);

    public Task<ApiResult> CambiarPasswordAsync(CambiarPasswordRequestDto input, CancellationToken ct = default) =>
        EnviarSinContenidoAsync(HttpMethod.Post, "api/auth/cambiar-password", input, ct);

    // Dashboard
    public Task<ApiResult<DashboardViewModel>> ObtenerDashboardAsync(CancellationToken ct = default) =>
        ObtenerAsync<DashboardViewModel>("api/dashboard", ct);

    // Clientes
    public Task<ApiResult<IReadOnlyList<Cliente>>> ListarClientesAsync(CancellationToken ct = default) =>
        ListarClientesAsync(null, ct);

    public Task<ApiResult<IReadOnlyList<Cliente>>> ListarClientesAsync(string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Cliente>>(ConstruirRutaConQuery("api/clientes", ("q", q)), ct);

    public Task<ApiResult<IReadOnlyList<ClienteResumenDto>>> ListarClientesResumenAsync(CancellationToken ct = default) =>
        ListarClientesResumenAsync(null, ct);

    public Task<ApiResult<IReadOnlyList<ClienteResumenDto>>> ListarClientesResumenAsync(string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<ClienteResumenDto>>(ConstruirRutaConQuery("api/clientes/resumen", ("q", q)), ct);

    public Task<ApiResult<Cliente>> ObtenerClienteAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Cliente>($"api/clientes/{id}", ct);

    public Task<ApiResult<ClienteDetalleDto>> ObtenerDetalleClienteAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<ClienteDetalleDto>($"api/clientes/{id}/detalle", ct);

    public Task<ApiResult<Cliente>> CrearClienteAsync(ClienteUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ClienteUpsertDto, Cliente>(HttpMethod.Post, "api/clientes", input, ct);

    public Task<ApiResult<Cliente>> EditarClienteAsync(int id, ClienteUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ClienteUpsertDto, Cliente>(HttpMethod.Put, $"api/clientes/{id}", input, ct);

    public Task<ApiResult> EliminarClienteAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/clientes/{id}", ct);

    // Vehículos
    public Task<ApiResult<IReadOnlyList<Vehiculo>>> ListarVehiculosAsync(int? clienteId = null, CancellationToken ct = default) =>
        ListarVehiculosAsync(clienteId, null, ct);

    public Task<ApiResult<IReadOnlyList<Vehiculo>>> ListarVehiculosAsync(int? clienteId, string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Vehiculo>>(
            ConstruirRutaConQuery("api/vehiculos", ("clienteId", clienteId?.ToString()), ("q", q)),
            ct);

    public Task<ApiResult<Vehiculo>> ObtenerVehiculoAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Vehiculo>($"api/vehiculos/{id}", ct);

    public Task<ApiResult<Vehiculo>> CrearVehiculoAsync(VehiculoInput input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<VehiculoInput, Vehiculo>(HttpMethod.Post, "api/vehiculos", input, ct);

    public Task<ApiResult<Vehiculo>> EditarVehiculoAsync(int id, VehiculoInput input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<VehiculoInput, Vehiculo>(HttpMethod.Put, $"api/vehiculos/{id}", input, ct);

    public Task<ApiResult> EliminarVehiculoAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/vehiculos/{id}", ct);

    // Mecánicos
    public Task<ApiResult<IReadOnlyList<Mecanico>>> ListarMecanicosAsync(CancellationToken ct = default) =>
        ListarMecanicosAsync(null, ct);

    public Task<ApiResult<IReadOnlyList<Mecanico>>> ListarMecanicosAsync(string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Mecanico>>(ConstruirRutaConQuery("api/mecanicos", ("q", q)), ct);

    public Task<ApiResult<Mecanico>> ObtenerMecanicoAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Mecanico>($"api/mecanicos/{id}", ct);

    public Task<ApiResult<Mecanico>> CrearMecanicoAsync(MecanicoUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<MecanicoUpsertDto, Mecanico>(HttpMethod.Post, "api/mecanicos", input, ct);

    public Task<ApiResult<Mecanico>> EditarMecanicoAsync(int id, MecanicoUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<MecanicoUpsertDto, Mecanico>(HttpMethod.Put, $"api/mecanicos/{id}", input, ct);

    public Task<ApiResult> EliminarMecanicoAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/mecanicos/{id}", ct);


    // Inspecciones
    public Task<ApiResult<IReadOnlyList<Inspeccion>>> ListarInspeccionesAsync(CancellationToken ct = default) =>
        ListarInspeccionesAsync(null, null, ct);

    public Task<ApiResult<IReadOnlyList<Inspeccion>>> ListarInspeccionesAsync(int? ordenId, string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Inspeccion>>(
            ConstruirRutaConQuery("api/inspecciones", ("ordenId", ordenId?.ToString()), ("q", q)),
            ct);

    // Búsqueda de inspecciones mediante AJAX
    public Task<ApiResult<IReadOnlyList<Inspeccion>>> BuscarInspeccionesAsync(
        string? busqueda, CancellationToken ct = default)
    {
        var ruta = "api/inspecciones";

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            ruta += $"?busqueda={Uri.EscapeDataString(busqueda.Trim())}";
        }

        return ObtenerAsync<IReadOnlyList<Inspeccion>>(ruta, ct);
    }

    public Task<ApiResult<Inspeccion>> ObtenerInspeccionAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Inspeccion>($"api/inspecciones/{id}", ct);

    public Task<ApiResult<Inspeccion>> CrearInspeccionAsync(InspeccionCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<InspeccionCreateDto, Inspeccion>(HttpMethod.Post, "api/inspecciones", input, ct);

    public Task<ApiResult<IReadOnlyList<EvidenciaInspeccion>>> ListarEvidenciasInspeccionAsync(int inspeccionId, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<EvidenciaInspeccion>>($"api/inspecciones/{inspeccionId}/evidencias", ct);

    public Task<ApiResult<EvidenciaInspeccion>> AgregarEvidenciaInspeccionAsync(int inspeccionId, EvidenciaCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<EvidenciaCreateDto, EvidenciaInspeccion>(HttpMethod.Post, $"api/inspecciones/{inspeccionId}/evidencias", input, ct);

    public Task<ApiResult> EliminarEvidenciaInspeccionAsync(int inspeccionId, int evidenciaId, CancellationToken ct = default) =>
        EliminarAsync($"api/inspecciones/{inspeccionId}/evidencias/{evidenciaId}", ct);



    // Observaciones de órdenes
    public Task<ApiResult<IReadOnlyList<ObservacionOrden>>> ListarObservacionesAsync(CancellationToken ct = default) =>
        ListarObservacionesAsync(null, null, ct);

    public Task<ApiResult<IReadOnlyList<ObservacionOrden>>> ListarObservacionesAsync(int? ordenId, string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<ObservacionOrden>>(
            ConstruirRutaConQuery("api/observaciones", ("ordenId", ordenId?.ToString()), ("q", q)),
            ct);

    // Búsqueda de observaciones mediante AJAX
    public Task<ApiResult<IReadOnlyList<ObservacionOrden>>> BuscarObservacionesAsync(
        string? busqueda, CancellationToken ct = default)
    {
        var ruta = "api/observaciones";

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            ruta += $"?busqueda={Uri.EscapeDataString(busqueda.Trim())}";
        }

        return ObtenerAsync<IReadOnlyList<ObservacionOrden>>(ruta, ct);
    }

    public Task<ApiResult<ObservacionOrden>> ObtenerObservacionAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<ObservacionOrden>($"api/observaciones/{id}", ct);

    public Task<ApiResult<ObservacionOrden>> CrearObservacionAsync(ObservacionCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ObservacionCreateDto, ObservacionOrden>(HttpMethod.Post, "api/observaciones", input, ct);

    // Órdenes de trabajo y desglose de servicios
    public Task<ApiResult<IReadOnlyList<OrdenResumenDto>>> ListarResumenOrdenesAsync(CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<OrdenResumenDto>>("api/ordenes/resumen", ct);

    public Task<ApiResult<IReadOnlyList<OrdenListadoDto>>> ListarOrdenesAsync(
        string? estado = null,
        int? mecanicoId = null,
        string? q = null,
        CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<OrdenListadoDto>>(
            ConstruirRutaConQuery(
                "api/ordenes",
                ("estado", estado),
                ("mecanicoId", mecanicoId?.ToString()),
                ("q", q)),
            ct);

    public Task<ApiResult<OrdenDetalleDto>> ObtenerDetalleOrdenAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<OrdenDetalleDto>($"api/ordenes/{id}", ct);

    public Task<ApiResult<IReadOnlyList<HistorialEstadoItemDto>>> ListarHistorialOrdenAsync(int ordenId, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<HistorialEstadoItemDto>>($"api/ordenes/{ordenId}/historial", ct);

    public Task<ApiResult<OrdenListadoDto>> CrearOrdenAsync(OrdenUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<OrdenUpsertDto, OrdenListadoDto>(HttpMethod.Post, "api/ordenes", input, ct);

    public Task<ApiResult<OrdenListadoDto>> EditarOrdenAsync(int id, OrdenUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<OrdenUpsertDto, OrdenListadoDto>(HttpMethod.Put, $"api/ordenes/{id}", input, ct);

    public Task<ApiResult<OrdenListadoDto>> CambiarEstadoOrdenAsync(int id, CambiarEstadoOrdenDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<CambiarEstadoOrdenDto, OrdenListadoDto>(HttpMethod.Post, $"api/ordenes/{id}/estado", input, ct);

    public Task<ApiResult<OrdenDetalleDto>> AgregarServicioOrdenAsync(int ordenId, OrdenServicioCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<OrdenServicioCreateDto, OrdenDetalleDto>(HttpMethod.Post, $"api/ordenes/{ordenId}/servicios", input, ct);

    public Task<ApiResult> QuitarServicioOrdenAsync(int ordenId, int ordenServicioId, CancellationToken ct = default) =>
        EliminarAsync($"api/ordenes/{ordenId}/servicios/{ordenServicioId}", ct);

    public Task<ApiResult> EliminarOrdenAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/ordenes/{id}", ct);

    // Catálogo de servicios
    public Task<ApiResult<IReadOnlyList<Servicio>>> ListarServiciosAsync(CancellationToken ct = default) =>
        ListarServiciosAsync(null, ct);

    public Task<ApiResult<IReadOnlyList<Servicio>>> ListarServiciosAsync(string? q, CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Servicio>>(ConstruirRutaConQuery("api/servicios", ("q", q)), ct);

    public Task<ApiResult<Servicio>> ObtenerServicioAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Servicio>($"api/servicios/{id}", ct);

    public Task<ApiResult<Servicio>> CrearServicioAsync(ServicioUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ServicioUpsertDto, Servicio>(HttpMethod.Post, "api/servicios", input, ct);

    public Task<ApiResult<Servicio>> EditarServicioAsync(int id, ServicioUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ServicioUpsertDto, Servicio>(HttpMethod.Put, $"api/servicios/{id}", input, ct);

    public Task<ApiResult> EliminarServicioAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/servicios/{id}", ct);

    // Autorizaciones CAI
    public Task<ApiResult<IReadOnlyList<CaiResumenDto>>> ListarCaisAsync(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<CaiResumenDto>>(
            ConstruirRutaConQuery("api/cai", ("estado", estado), ("q", q)),
            ct);

    public Task<ApiResult<CAI>> ObtenerCaiAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<CAI>($"api/cai/{id}", ct);

    public Task<ApiResult<CaiResumenDto>> CrearCaiAsync(CaiUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<CaiUpsertDto, CaiResumenDto>(HttpMethod.Post, "api/cai", input, ct);

    public Task<ApiResult<CaiResumenDto>> EditarCaiAsync(int id, CaiUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<CaiUpsertDto, CaiResumenDto>(HttpMethod.Put, $"api/cai/{id}", input, ct);

    public Task<ApiResult> EliminarCaiAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/cai/{id}", ct);

    // Facturas y detalle
    public Task<ApiResult<IReadOnlyList<FacturaListadoDto>>> ListarFacturasAsync(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<FacturaListadoDto>>(
            ConstruirRutaConQuery("api/facturas", ("estado", estado), ("q", q)),
            ct);

    public Task<ApiResult<FacturaPreviaOrdenDto>> PrepararFacturaDesdeOrdenAsync(int ordenId, CancellationToken ct = default) =>
        ObtenerAsync<FacturaPreviaOrdenDto>($"api/facturas/preparar/{ordenId}", ct);

    public Task<ApiResult<FacturaDetalleDto>> ObtenerFacturaAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<FacturaDetalleDto>($"api/facturas/{id}", ct);

    public Task<ApiResult<FacturaDetalleDto>> EmitirFacturaAsync(FacturaCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<FacturaCreateDto, FacturaDetalleDto>(HttpMethod.Post, "api/facturas", input, ct);

    public Task<ApiResult<FacturaDetalleDto>> AnularFacturaAsync(int id, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<object, FacturaDetalleDto>(HttpMethod.Post, $"api/facturas/{id}/anular", new { }, ct);

    // Usuarios y asignación de roles
    public Task<ApiResult<IReadOnlyList<UsuarioListadoDto>>> ListarUsuariosAsync(
        string? rol = null,
        string? q = null,
        CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<UsuarioListadoDto>>(
            ConstruirRutaConQuery("api/usuarios", ("rol", rol), ("q", q)),
            ct);

    public Task<ApiResult<UsuariosCatalogosDto>> ObtenerCatalogosUsuariosAsync(CancellationToken ct = default) =>
        ObtenerAsync<UsuariosCatalogosDto>("api/usuarios/catalogos", ct);

    public Task<ApiResult<UsuarioListadoDto>> ObtenerUsuarioAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<UsuarioListadoDto>($"api/usuarios/{id}", ct);

    public Task<ApiResult<UsuarioListadoDto>> CrearUsuarioAsync(UsuarioCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<UsuarioCreateDto, UsuarioListadoDto>(HttpMethod.Post, "api/usuarios", input, ct);

    public Task<ApiResult<UsuarioListadoDto>> EditarUsuarioAsync(int id, UsuarioUpdateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<UsuarioUpdateDto, UsuarioListadoDto>(HttpMethod.Put, $"api/usuarios/{id}", input, ct);

    public Task<ApiResult<UsuarioListadoDto>> AlternarEstadoUsuarioAsync(int id, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<object, UsuarioListadoDto>(HttpMethod.Post, $"api/usuarios/{id}/alternar-estado", new { }, ct);

    public Task<ApiResult> EliminarUsuarioAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/usuarios/{id}", ct);

    // Gestor documental (File Browser híbrido) y evidencias
    public Task<ApiResult<EstadoGestorDocumentalDto>> ObtenerEstadoGestorDocumentalAsync(CancellationToken ct = default) =>
        ObtenerAsync<EstadoGestorDocumentalDto>("api/evidencias/estado-gestor", ct);

    public async Task<ApiResult<EvidenciaItemDto>> SubirEvidenciaOrdenAsync(
        int ordenId,
        IFormFile? archivo,
        string? rutaArchivo,
        string? descripcion,
        string? etapa,
        int? inspeccionId = null,
        CancellationToken ct = default)
    {
        try
        {
            using var form = new MultipartFormDataContent();

            if (archivo is { Length: > 0 })
            {
                var streamContent = new StreamContent(archivo.OpenReadStream());
                if (!string.IsNullOrWhiteSpace(archivo.ContentType))
                {
                    streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(archivo.ContentType);
                }
                form.Add(streamContent, "archivo", archivo.FileName);
            }

            if (!string.IsNullOrWhiteSpace(rutaArchivo))
                form.Add(new StringContent(rutaArchivo.Trim()), "rutaArchivo");

            if (!string.IsNullOrWhiteSpace(descripcion))
                form.Add(new StringContent(descripcion.Trim()), "descripcion");

            if (!string.IsNullOrWhiteSpace(etapa))
                form.Add(new StringContent(etapa.Trim()), "etapa");

            if (inspeccionId.HasValue)
                form.Add(new StringContent(inspeccionId.Value.ToString()), "inspeccionId");

            using var respuesta = await http.PostAsync($"api/evidencias/orden/{ordenId}/subir", form, ct);
            return await ProcesarRespuestaAsync<EvidenciaItemDto>(respuesta, ct);
        }
        catch (HttpRequestException)
        {
            return ApiResult<EvidenciaItemDto>.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult<EvidenciaItemDto>.Indisponible("El servicio API tardó demasiado en responder al subir el archivo.");
        }
    }

    public async Task<ApiResult<(byte[] Bytes, string ContentType, string FileName)>> DescargarEvidenciaArchivoAsync(
        int evidenciaId,
        CancellationToken ct = default)
    {
        try
        {
            using var respuesta = await http.GetAsync($"api/evidencias/{evidenciaId}/archivo", ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                var (notFound, unauthorized, errores, mensaje) = await LeerErrorAsync(respuesta, ct);
                return new ApiResult<(byte[], string, string)>(false, default, notFound, unauthorized, false, errores, mensaje);
            }

            var bytes = await respuesta.Content.ReadAsByteArrayAsync(ct);
            var contentType = respuesta.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                ?? $"evidencia-{evidenciaId}";

            return ApiResult<(byte[], string, string)>.Ok((bytes, contentType, fileName));
        }
        catch (HttpRequestException)
        {
            return ApiResult<(byte[], string, string)>.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult<(byte[], string, string)>.Indisponible("El servicio API tardó demasiado en responder.");
        }
    }

    public Task<ApiResult> EliminarEvidenciaAsync(int evidenciaId, CancellationToken ct = default) =>
        EliminarAsync($"api/evidencias/{evidenciaId}", ct);

    // Portal Mecánico
    public Task<ApiResult<PortalMecanicoResumenDto>> ObtenerResumenMecanicoAsync(
        string? estado = null,
        string? q = null,
        CancellationToken ct = default) =>
        ObtenerAsync<PortalMecanicoResumenDto>(
            ConstruirRutaConQuery("api/portal/mecanico/resumen", ("estado", estado), ("q", q)),
            ct);

    public Task<ApiResult<OrdenDetalleDto>> ObtenerOrdenMecanicoAsync(int ordenId, CancellationToken ct = default) =>
        ObtenerAsync<OrdenDetalleDto>($"api/portal/mecanico/ordenes/{ordenId}", ct);

    public Task<ApiResult<OrdenDetalleDto>> CambiarEstadoOrdenMecanicoAsync(int ordenId, CambiarEstadoOrdenDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<CambiarEstadoOrdenDto, OrdenDetalleDto>(HttpMethod.Post, $"api/portal/mecanico/ordenes/{ordenId}/estado", input, ct);

    public Task<ApiResult<ObservacionOrden>> AgregarObservacionMecanicoAsync(int ordenId, ObservacionCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ObservacionCreateDto, ObservacionOrden>(HttpMethod.Post, $"api/portal/mecanico/ordenes/{ordenId}/observaciones", input, ct);

    public Task<ApiResult<Inspeccion>> RegistrarInspeccionMecanicoAsync(int ordenId, InspeccionCreateDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<InspeccionCreateDto, Inspeccion>(HttpMethod.Post, $"api/portal/mecanico/ordenes/{ordenId}/inspecciones", input, ct);

    // Portal Cliente
    public Task<ApiResult<PortalClienteResumenDto>> ObtenerResumenClienteAsync(CancellationToken ct = default) =>
        ObtenerAsync<PortalClienteResumenDto>("api/portal/cliente/resumen", ct);

    public Task<ApiResult<OrdenDetalleDto>> ObtenerOrdenClienteAsync(int ordenId, CancellationToken ct = default) =>
        ObtenerAsync<OrdenDetalleDto>($"api/portal/cliente/ordenes/{ordenId}", ct);

    public Task<ApiResult<FacturaDetalleDto>> ObtenerFacturaClienteAsync(int facturaId, CancellationToken ct = default) =>
        ObtenerAsync<FacturaDetalleDto>($"api/portal/cliente/facturas/{facturaId}", ct);

    private static string ConstruirRutaConQuery(string rutaBase, params (string Clave, string? Valor)[] parametros)
    {
        var activos = parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p => $"{Uri.EscapeDataString(p.Clave)}={Uri.EscapeDataString(p.Valor!.Trim())}")
            .ToArray();

        return activos.Length == 0 ? rutaBase : $"{rutaBase}?{string.Join("&", activos)}";
    }

    private async Task<ApiResult<TResponse>> ObtenerAsync<TResponse>(string ruta, CancellationToken ct)
    {
        try
        {
            using var respuesta = await http.GetAsync(ruta, ct);
            return await ProcesarRespuestaAsync<TResponse>(respuesta, ct);
        }
        catch (HttpRequestException)
        {
            return ApiResult<TResponse>.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult<TResponse>.Indisponible("El servicio API tardó demasiado en responder.");
        }
    }


    private async Task<ApiResult<TResponse>> EnviarConRespuestaAsync<TRequest, TResponse>(
        HttpMethod metodo,
        string ruta,
        TRequest carga,
        CancellationToken ct)
    {
        try
        {
            using var solicitud = new HttpRequestMessage(metodo, ruta)
            {
                Content = JsonContent.Create(carga)
            };
            using var respuesta = await http.SendAsync(solicitud, ct);
            return await ProcesarRespuestaAsync<TResponse>(respuesta, ct);
        }
        catch (HttpRequestException)
        {
            return ApiResult<TResponse>.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult<TResponse>.Indisponible("El servicio API tardó demasiado en responder.");
        }
    }

    private async Task<ApiResult> EnviarSinContenidoAsync<TRequest>(
        HttpMethod metodo,
        string ruta,
        TRequest carga,
        CancellationToken ct)
    {
        try
        {
            using var solicitud = new HttpRequestMessage(metodo, ruta)
            {
                Content = JsonContent.Create(carga)
            };
            using var respuesta = await http.SendAsync(solicitud, ct);
            if (respuesta.IsSuccessStatusCode)
                return ApiResult.Ok();

            var (notFound, unauthorized, errores, mensaje) = await LeerErrorAsync(respuesta, ct);
            return new ApiResult(false, notFound, unauthorized, false, errores, mensaje);
        }
        catch (HttpRequestException)
        {
            return ApiResult.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult.Indisponible("El servicio API tardó demasiado en responder.");
        }
    }

    private async Task<ApiResult> EliminarAsync(string ruta, CancellationToken ct)
    {
        try
        {
            using var respuesta = await http.DeleteAsync(ruta, ct);
            if (respuesta.IsSuccessStatusCode)
                return ApiResult.Ok();

            var (notFound, unauthorized, errores, mensaje) = await LeerErrorAsync(respuesta, ct);
            return new ApiResult(false, notFound, unauthorized, false, errores, mensaje);
        }
        catch (HttpRequestException)
        {
            return ApiResult.Indisponible();
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApiResult.Indisponible("El servicio API tardó demasiado en responder.");
        }
    }

    private static async Task<ApiResult<TResponse>> ProcesarRespuestaAsync<TResponse>(
        HttpResponseMessage respuesta,
        CancellationToken ct)
    {
        if (respuesta.IsSuccessStatusCode)
        {
            var datos = await respuesta.Content.ReadFromJsonAsync<TResponse>(JsonOptions, ct);
            return datos is not null
                ? ApiResult<TResponse>.Ok(datos)
                : new ApiResult<TResponse>(false, MensajeGeneral: "Respuesta vacía del servidor API.");
        }

        var (notFound, unauthorized, errores, mensaje) = await LeerErrorAsync(respuesta, ct);
        return new ApiResult<TResponse>(false, default, notFound, unauthorized, false, errores, mensaje);
    }

    private static async Task<(bool NotFound, bool Unauthorized, IReadOnlyDictionary<string, string[]>? Errores, string? Mensaje)> LeerErrorAsync(
        HttpResponseMessage respuesta,
        CancellationToken ct)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
            return (true, false, null, "El registro solicitado no existe.");

        var esNoAutorizado = respuesta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

        try
        {
            var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>(JsonOptions, ct);
            if (problema is not null)
            {
                var errores = problema.Errors.Count > 0
                    ? problema.Errors.ToDictionary(k => k.Key, v => v.Value)
                    : null;
                return (false, esNoAutorizado, errores, problema.Detail ?? problema.Title);
            }
        }
        catch (JsonException)
        {
            // Contenido no JSON; se devuelve mensaje estándar por código HTTP.
        }

        return (false, esNoAutorizado, null, $"Error HTTP {(int)respuesta.StatusCode} al comunicarse con la API.");
    }
}
