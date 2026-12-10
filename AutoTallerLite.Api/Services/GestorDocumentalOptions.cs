using AutoTallerLite.Models;

namespace AutoTallerLite.Api.Services;

public sealed class GestorDocumentalOptions
{
    public const string SectionName = "GestorDocumental";

    /// <summary>
    /// "Local" (carpeta local estructurada lista para montar en File Browser)
    /// o "FileBrowser" (subida/lectura directa contra la API REST de File Browser).
    /// </summary>
    public string Proveedor { get; set; } = EvidenciaInspeccion.ProveedorLocal;

    /// <summary>
    /// Carpeta raíz local (relativa a ContentRootPath o absoluta) donde se guardan las evidencias
    /// y que se monta en /srv cuando se levanta File Browser.
    /// </summary>
    public string RutaLocalBase { get; set; } = "Storage/filebrowser";

    public int TamanoMaximoMb { get; set; } = 10;

    public FileBrowserOptions FileBrowser { get; set; } = new();
}

public sealed class FileBrowserOptions
{
    public string BaseUrl { get; set; } = "http://localhost:8085";
    public string PublicUrl { get; set; } = "http://localhost:8085";
    public string Usuario { get; set; } = "admin";
    public string Password { get; set; } = "AutoTallerFB2026!";
    public string CarpetaRaiz { get; set; } = "/evidencias";
    public bool FallbackALocalSiNoDisponible { get; set; } = true;
}

