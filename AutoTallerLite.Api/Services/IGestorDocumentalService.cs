using AutoTallerLite.Contracts;

namespace AutoTallerLite.Api.Services;

public sealed record ResultadoCargaDocumento(
    string RutaArchivo,
    string NombreOriginal,
    string TipoContenido,
    string ProveedorAlmacenamiento);

public sealed record DocumentoDescarga(
    Stream Contenido,
    string TipoContenido,
    string NombreArchivo);

public interface IGestorDocumentalService
{
    int TamanoMaximoMb { get; }
    bool EsExtensionPermitida(string? nombreArchivo);
    string ResolverTipoContenido(string? nombreArchivo, string? contentTypeReportado);

    Task<ResultadoCargaDocumento> GuardarArchivoAsync(
        int ordenId,
        int? inspeccionId,
        string nombreOriginal,
        string? contentType,
        Stream contenido,
        CancellationToken ct = default);

    Task<DocumentoDescarga?> ObtenerArchivoAsync(
        string rutaArchivo,
        string proveedorAlmacenamiento,
        string? nombreOriginal,
        string? tipoContenido,
        CancellationToken ct = default);

    Task EliminarArchivoAsync(
        string rutaArchivo,
        string proveedorAlmacenamiento,
        CancellationToken ct = default);

    Task<EstadoGestorDocumentalDto> ObtenerEstadoAsync(CancellationToken ct = default);
}

