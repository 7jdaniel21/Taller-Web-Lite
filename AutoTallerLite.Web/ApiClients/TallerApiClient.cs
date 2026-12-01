using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AutoTallerLite.ApiClients;

public sealed record ApiResult(
    bool IsSuccess,
    bool NotFound = false,
    bool Unauthorized = false,
    IReadOnlyDictionary<string, string[]>? Errores = null,
    string? MensajeGeneral = null)
{
    public static ApiResult Ok() => new(true);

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
    IReadOnlyDictionary<string, string[]>? Errores = null,
    string? MensajeGeneral = null)
{
    public static ApiResult<T> Ok(T value) => new(true, value);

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

    // Autenticación
    public Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<LoginRequestDto, LoginResponseDto>(HttpMethod.Post, "api/auth/login", input, ct);

    // Dashboard
    public Task<ApiResult<DashboardViewModel>> ObtenerDashboardAsync(CancellationToken ct = default) =>
        ObtenerAsync<DashboardViewModel>("api/dashboard", ct);

    // Clientes
    public Task<ApiResult<IReadOnlyList<Cliente>>> ListarClientesAsync(CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Cliente>>("api/clientes", ct);

    public Task<ApiResult<Cliente>> ObtenerClienteAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<Cliente>($"api/clientes/{id}", ct);

    public Task<ApiResult<Cliente>> CrearClienteAsync(ClienteUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ClienteUpsertDto, Cliente>(HttpMethod.Post, "api/clientes", input, ct);

    public Task<ApiResult<Cliente>> EditarClienteAsync(int id, ClienteUpsertDto input, CancellationToken ct = default) =>
        EnviarConRespuestaAsync<ClienteUpsertDto, Cliente>(HttpMethod.Put, $"api/clientes/{id}", input, ct);

    public Task<ApiResult> EliminarClienteAsync(int id, CancellationToken ct = default) =>
        EliminarAsync($"api/clientes/{id}", ct);

    // Vehículos
    public Task<ApiResult<IReadOnlyList<Vehiculo>>> ListarVehiculosAsync(CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<Vehiculo>>("api/vehiculos", ct);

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
        ObtenerAsync<IReadOnlyList<Mecanico>>("api/mecanicos", ct);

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
        ObtenerAsync<IReadOnlyList<Inspeccion>>("api/inspecciones", ct);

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



    // Observaciones de órdenes
    public Task<ApiResult<IReadOnlyList<ObservacionOrden>>> ListarObservacionesAsync(CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<ObservacionOrden>>("api/observaciones", ct);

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

    // Órdenes (resumen para desplegables y base de Sprint 3)
    public Task<ApiResult<IReadOnlyList<OrdenResumenDto>>> ListarResumenOrdenesAsync(CancellationToken ct = default) =>
        ObtenerAsync<IReadOnlyList<OrdenResumenDto>>("api/ordenes/resumen", ct);

    private async Task<ApiResult<TResponse>> ObtenerAsync<TResponse>(string ruta, CancellationToken ct)
    {
        using var respuesta = await http.GetAsync(ruta, ct);
        return await ProcesarRespuestaAsync<TResponse>(respuesta, ct);
    }


    private async Task<ApiResult<TResponse>> EnviarConRespuestaAsync<TRequest, TResponse>(
        HttpMethod metodo,
        string ruta,
        TRequest carga,
        CancellationToken ct)
    {
        using var solicitud = new HttpRequestMessage(metodo, ruta)
        {
            Content = JsonContent.Create(carga)
        };
        using var respuesta = await http.SendAsync(solicitud, ct);
        return await ProcesarRespuestaAsync<TResponse>(respuesta, ct);
    }

    private async Task<ApiResult> EliminarAsync(string ruta, CancellationToken ct)
    {
        using var respuesta = await http.DeleteAsync(ruta, ct);
        if (respuesta.IsSuccessStatusCode)
            return ApiResult.Ok();

        var (notFound, unauthorized, errores, mensaje) = await LeerErrorAsync(respuesta, ct);
        return new ApiResult(false, notFound, unauthorized, errores, mensaje);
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
        return new ApiResult<TResponse>(false, default, notFound, unauthorized, errores, mensaje);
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

