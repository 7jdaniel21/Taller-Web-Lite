using System.Net;
using System.Net.Http.Json;
using AutoTallerLite.Contracts;
using AutoTallerLite.Models;
using Microsoft.Extensions.Options;

namespace AutoTallerLite.Api.Services;

public sealed class GestorDocumentalHibridoService(
    HttpClient http,
    IOptions<GestorDocumentalOptions> optionsMonitor,
    IWebHostEnvironment env,
    ILogger<GestorDocumentalHibridoService> logger) : IGestorDocumentalService
{
    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf"
    };

    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static string? _cachedToken;
    private static DateTime _tokenExpiraUtc = DateTime.MinValue;

    private GestorDocumentalOptions Opts => optionsMonitor.Value;

    public int TamanoMaximoMb => Math.Clamp(Opts.TamanoMaximoMb, 1, 50);

    public bool EsExtensionPermitida(string? nombreArchivo)
    {
        var ext = Path.GetExtension(nombreArchivo ?? string.Empty);
        return !string.IsNullOrWhiteSpace(ext) && ExtensionesPermitidas.Contains(ext);
    }

    public string ResolverTipoContenido(string? nombreArchivo, string? contentTypeReportado)
    {
        var ext = Path.GetExtension(nombreArchivo ?? string.Empty).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            _ => string.IsNullOrWhiteSpace(contentTypeReportado)
                ? "application/octet-stream"
                : contentTypeReportado
        };
    }

    public async Task<ResultadoCargaDocumento> GuardarArchivoAsync(
        int ordenId,
        int? inspeccionId,
        string nombreOriginal,
        string? contentType,
        Stream contenido,
        CancellationToken ct = default)
    {
        var nombreLimpio = Path.GetFileName(nombreOriginal.Trim());
        var extension = Path.GetExtension(nombreLimpio).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !ExtensionesPermitidas.Contains(extension))
        {
            throw new InvalidOperationException("Formato de archivo no permitido. Usa JPG, PNG, WEBP o PDF.");
        }

        var mime = ResolverTipoContenido(nombreLimpio, contentType);
        var carpetaRaiz = NormalizarCarpetaRaiz(Opts.FileBrowser.CarpetaRaiz);
        var subcarpeta = inspeccionId.HasValue ? $"inspeccion-{inspeccionId.Value}" : "proceso";
        var nombreArchivoUnico = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}{extension}";
        var rutaRelativa = $"{carpetaRaiz}/ordenes/orden-{ordenId:D5}/{subcarpeta}/{nombreArchivoUnico}";

        // Copiamos a memoria si debemos soportar fallback ante fallo de red de File Browser.
        await using var buffer = new MemoryStream();
        await contenido.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();

        if (EsModoFileBrowser())
        {
            try
            {
                await SubirAFileBrowserAsync(rutaRelativa, bytes, mime, ct);
                return new ResultadoCargaDocumento(
                    RutaArchivo: rutaRelativa,
                    NombreOriginal: nombreLimpio,
                    TipoContenido: mime,
                    ProveedorAlmacenamiento: EvidenciaInspeccion.ProveedorFileBrowser);
            }
            catch (Exception ex) when (Opts.FileBrowser.FallbackALocalSiNoDisponible)
            {
                logger.LogWarning(
                    ex,
                    "File Browser no disponible en {BaseUrl}; guardando evidencia en modo local estructurado.",
                    Opts.FileBrowser.BaseUrl);
            }
        }

        await GuardarEnDiscoLocalAsync(rutaRelativa, bytes, ct);
        return new ResultadoCargaDocumento(
            RutaArchivo: rutaRelativa,
            NombreOriginal: nombreLimpio,
            TipoContenido: mime,
            ProveedorAlmacenamiento: EvidenciaInspeccion.ProveedorLocal);
    }

    public async Task<DocumentoDescarga?> ObtenerArchivoAsync(
        string rutaArchivo,
        string proveedorAlmacenamiento,
        string? nombreOriginal,
        string? tipoContenido,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rutaArchivo))
            return null;

        var nombreDescarga = string.IsNullOrWhiteSpace(nombreOriginal)
            ? Path.GetFileName(rutaArchivo)
            : nombreOriginal;
        var mime = ResolverTipoContenido(nombreDescarga, tipoContenido);

        if (string.Equals(proveedorAlmacenamiento, EvidenciaInspeccion.ProveedorFileBrowser, StringComparison.OrdinalIgnoreCase))
        {
            var desdeFileBrowser = await DescargarDesdeFileBrowserAsync(rutaArchivo, mime, nombreDescarga, ct);
            if (desdeFileBrowser is not null)
                return desdeFileBrowser;

            // Si File Browser está apuntando al mismo volumen local y está apagado, intentamos leer del disco local.
            return LeerDesdeDiscoLocal(rutaArchivo, mime, nombreDescarga);
        }

        if (string.Equals(proveedorAlmacenamiento, EvidenciaInspeccion.ProveedorLocal, StringComparison.OrdinalIgnoreCase))
        {
            return LeerDesdeDiscoLocal(rutaArchivo, mime, nombreDescarga);
        }

        return null;
    }

    public async Task EliminarArchivoAsync(
        string rutaArchivo,
        string proveedorAlmacenamiento,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rutaArchivo))
            return;

        if (string.Equals(proveedorAlmacenamiento, EvidenciaInspeccion.ProveedorFileBrowser, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await EliminarDeFileBrowserAsync(rutaArchivo, ct);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo eliminar el archivo {Ruta} en File Browser.", rutaArchivo);
            }
        }

        EliminarDeDiscoLocal(rutaArchivo);
    }

    public async Task<EstadoGestorDocumentalDto> ObtenerEstadoAsync(CancellationToken ct = default)
    {
        var baseUrl = (Opts.FileBrowser.BaseUrl ?? string.Empty).Trim().TrimEnd('/');
        var publicUrl = string.IsNullOrWhiteSpace(Opts.FileBrowser.PublicUrl)
            ? baseUrl
            : Opts.FileBrowser.PublicUrl.Trim().TrimEnd('/');
        var rutaLocal = ResolverDirectorioBaseLocal();
        var fileBrowserDisponible = false;
        string mensaje;

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(60));
                using var resp = await http.GetAsync($"{baseUrl}/health", cts.Token);
                fileBrowserDisponible = resp.IsSuccessStatusCode;
            }
            catch
            {
                fileBrowserDisponible = false;
            }
        }

        if (EsModoFileBrowser())
        {
            mensaje = fileBrowserDisponible
                ? "Conectado a File Browser por API REST. Las evidencias se almacenan y consultan directamente desde el gestor documental."
                : Opts.FileBrowser.FallbackALocalSiNoDisponible
                    ? "File Browser configurado pero sin respuesta en este momento; el respaldo local estructurado está activo."
                    : "File Browser configurado pero sin conexión. Verifica que el servicio esté iniciado.";
        }
        else
        {
            mensaje = fileBrowserDisponible
                ? "Modo Local estructurado activo y File Browser detectado en ejecución sobre la misma carpeta raíz."
                : "Modo Local estructurado activo (listo para File Browser). Al iniciar File Browser montando esta carpeta, todas las evidencias serán visibles al instante.";
        }

        return new EstadoGestorDocumentalDto
        {
            ProveedorConfigurado = Opts.Proveedor,
            FileBrowserDisponible = fileBrowserDisponible,
            FallbackLocalActivo = Opts.FileBrowser.FallbackALocalSiNoDisponible,
            RutaLocalBase = rutaLocal,
            FileBrowserBaseUrl = baseUrl,
            FileBrowserPublicUrl = publicUrl,
            CarpetaRaizFileBrowser = NormalizarCarpetaRaiz(Opts.FileBrowser.CarpetaRaiz),
            TamanoMaximoMb = TamanoMaximoMb,
            MensajeEstado = mensaje
        };
    }

    private bool EsModoFileBrowser() =>
        string.Equals(Opts.Proveedor, EvidenciaInspeccion.ProveedorFileBrowser, StringComparison.OrdinalIgnoreCase);

    private string ResolverDirectorioBaseLocal()
    {
        var configured = string.IsNullOrWhiteSpace(Opts.RutaLocalBase)
            ? "Storage/filebrowser"
            : Opts.RutaLocalBase.Trim();

        return Path.IsPathRooted(configured)
            ? configured
            : Path.GetFullPath(Path.Combine(env.ContentRootPath, configured));
    }

    private string? ResolverRutaSeguraLocal(string rutaRelativa)
    {
        var limpia = rutaRelativa.Trim().Replace('\\', '/').TrimStart('/');
        if (limpia.Contains("..", StringComparison.Ordinal))
            return null;

        var baseDir = ResolverDirectorioBaseLocal();
        var rutaCompleta = Path.GetFullPath(Path.Combine(baseDir, limpia));
        if (!rutaCompleta.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
            return null;

        return rutaCompleta;
    }

    private async Task GuardarEnDiscoLocalAsync(string rutaRelativa, byte[] bytes, CancellationToken ct)
    {
        var rutaFisica = ResolverRutaSeguraLocal(rutaRelativa)
            ?? throw new InvalidOperationException("Ruta de almacenamiento local inválida.");

        var directorio = Path.GetDirectoryName(rutaFisica);
        if (!string.IsNullOrWhiteSpace(directorio))
            Directory.CreateDirectory(directorio);

        await File.WriteAllBytesAsync(rutaFisica, bytes, ct);
    }

    private DocumentoDescarga? LeerDesdeDiscoLocal(string rutaRelativa, string mime, string nombreDescarga)
    {
        var rutaFisica = ResolverRutaSeguraLocal(rutaRelativa);
        if (rutaFisica is not null && File.Exists(rutaFisica))
        {
            var stream = new FileStream(rutaFisica, FileMode.Open, FileAccess.Read, FileShare.Read);
            return new DocumentoDescarga(stream, mime, nombreDescarga);
        }

        // Compatibilidad con evidencias antiguas subidas en wwwroot/uploads/evidencias del proyecto Web.
        if (rutaRelativa.StartsWith("/uploads/evidencias/", StringComparison.OrdinalIgnoreCase))
        {
            var nombre = Path.GetFileName(rutaRelativa);
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                var webUploads = Path.GetFullPath(
                    Path.Combine(env.ContentRootPath, "..", "AutoTallerLite.Web", "wwwroot", "uploads", "evidencias", nombre));
                if (File.Exists(webUploads))
                {
                    var stream = new FileStream(webUploads, FileMode.Open, FileAccess.Read, FileShare.Read);
                    return new DocumentoDescarga(stream, mime, nombreDescarga);
                }
            }
        }

        return null;
    }

    private void EliminarDeDiscoLocal(string rutaRelativa)
    {
        var rutaFisica = ResolverRutaSeguraLocal(rutaRelativa);
        if (rutaFisica is not null && File.Exists(rutaFisica))
        {
            File.Delete(rutaFisica);
        }
    }

    private async Task SubirAFileBrowserAsync(string rutaRelativa, byte[] bytes, string mime, CancellationToken ct)
    {
        var baseUrl = Opts.FileBrowser.BaseUrl.TrimEnd('/');
        var token = await ObtenerTokenFileBrowserAsync(false, ct);

        await AsegurarDirectoriosFileBrowserAsync(baseUrl, rutaRelativa, token, ct);

        var urlArchivo = $"{baseUrl}/api/resources{EscaparRuta(rutaRelativa)}?override=true";
        using var respuesta = await EnviarPeticionFileBrowserAsync(
            HttpMethod.Post,
            urlArchivo,
            token,
            () =>
            {
                var content = new ByteArrayContent(bytes);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mime);
                return content;
            },
            ct);

        respuesta.EnsureSuccessStatusCode();
    }

    private async Task AsegurarDirectoriosFileBrowserAsync(string baseUrl, string rutaArchivo, string token, CancellationToken ct)
    {
        var segmentos = rutaArchivo.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segmentos.Length <= 1)
            return;

        var acumulado = string.Empty;
        for (var i = 0; i < segmentos.Length - 1; i++)
        {
            acumulado += "/" + Uri.EscapeDataString(segmentos[i]);
            var urlDir = $"{baseUrl}/api/resources{acumulado}/";
            using var resp = await EnviarPeticionFileBrowserAsync(HttpMethod.Post, urlDir, token, null, ct);
            if (!resp.IsSuccessStatusCode && resp.StatusCode != HttpStatusCode.Conflict)
            {
                // Algunos setups de File Browser devuelven 409 o 400 si ya existe; ignoramos si no es auth error.
                logger.LogDebug("Creación de carpeta {Dir} en File Browser devolvió {Status}.", acumulado, resp.StatusCode);
            }
        }
    }

    private async Task<DocumentoDescarga?> DescargarDesdeFileBrowserAsync(
        string rutaRelativa,
        string mime,
        string nombreDescarga,
        CancellationToken ct)
    {
        try
        {
            var baseUrl = Opts.FileBrowser.BaseUrl.TrimEnd('/');
            var token = await ObtenerTokenFileBrowserAsync(false, ct);
            var urlRaw = $"{baseUrl}/api/raw{EscaparRuta(rutaRelativa)}";

            using var resp = await EnviarPeticionFileBrowserAsync(HttpMethod.Get, urlRaw, token, null, ct);
            if (!resp.IsSuccessStatusCode)
                return null;

            var ms = new MemoryStream();
            await resp.Content.CopyToAsync(ms, ct);
            ms.Position = 0;

            var contentType = resp.Content.Headers.ContentType?.MediaType ?? mime;
            return new DocumentoDescarga(ms, contentType, nombreDescarga);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error al descargar {Ruta} desde File Browser.", rutaRelativa);
            return null;
        }
    }

    private async Task EliminarDeFileBrowserAsync(string rutaRelativa, CancellationToken ct)
    {
        var baseUrl = Opts.FileBrowser.BaseUrl.TrimEnd('/');
        var token = await ObtenerTokenFileBrowserAsync(false, ct);
        var url = $"{baseUrl}/api/resources{EscaparRuta(rutaRelativa)}";

        using var resp = await EnviarPeticionFileBrowserAsync(HttpMethod.Delete, url, token, null, ct);
        if (!resp.IsSuccessStatusCode && resp.StatusCode != HttpStatusCode.NotFound)
        {
            resp.EnsureSuccessStatusCode();
        }
    }

    private async Task<HttpResponseMessage> EnviarPeticionFileBrowserAsync(
        HttpMethod metodo,
        string url,
        string token,
        Func<HttpContent>? crearContenido,
        CancellationToken ct)
    {
        using var req1 = new HttpRequestMessage(metodo, url);
        req1.Headers.TryAddWithoutValidation("X-Auth", token);
        if (crearContenido is not null)
            req1.Content = crearContenido();

        var resp1 = await http.SendAsync(req1, ct);
        if (resp1.StatusCode != HttpStatusCode.Unauthorized)
            return resp1;

        resp1.Dispose();
        var nuevoToken = await ObtenerTokenFileBrowserAsync(true, ct);
        using var req2 = new HttpRequestMessage(metodo, url);
        req2.Headers.TryAddWithoutValidation("X-Auth", nuevoToken);
        if (crearContenido is not null)
            req2.Content = crearContenido();

        return await http.SendAsync(req2, ct);
    }

    private async Task<string> ObtenerTokenFileBrowserAsync(bool forzarRenovacion, CancellationToken ct)
    {
        if (!forzarRenovacion && !string.IsNullOrWhiteSpace(_cachedToken) && DateTime.UtcNow < _tokenExpiraUtc)
            return _cachedToken;

        await TokenLock.WaitAsync(ct);
        try
        {
            if (!forzarRenovacion && !string.IsNullOrWhiteSpace(_cachedToken) && DateTime.UtcNow < _tokenExpiraUtc)
                return _cachedToken;

            var baseUrl = Opts.FileBrowser.BaseUrl.TrimEnd('/');
            using var resp = await http.PostAsJsonAsync(
                $"{baseUrl}/api/login",
                new
                {
                    username = Opts.FileBrowser.Usuario,
                    password = Opts.FileBrowser.Password
                },
                ct);

            resp.EnsureSuccessStatusCode();
            var token = (await resp.Content.ReadAsStringAsync(ct)).Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("File Browser devolvió un token vacío.");

            _cachedToken = token;
            _tokenExpiraUtc = DateTime.UtcNow.AddMinutes(20);
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    private static string NormalizarCarpetaRaiz(string? carpeta)
    {
        if (string.IsNullOrWhiteSpace(carpeta))
            return "/evidencias";

        var limpia = "/" + carpeta.Trim().Replace('\\', '/').Trim('/');
        return limpia == "/" ? "/evidencias" : limpia;
    }

    private static string EscaparRuta(string ruta)
    {
        var segmentos = ruta.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return "/" + string.Join("/", segmentos.Select(Uri.EscapeDataString));
    }
}

