using System.Text.RegularExpressions;

namespace AutoTallerLite.Validation;

/// <summary>
/// Patrones y utilidades centralizadas de validación reutilizables entre API, Web y Contratos.
/// </summary>
public static partial class ValidationPatterns
{
    public const string DniPattern = @"^\d{13}$";
    public const string RtnPattern = @"^\d{14}$";
    public const string TelefonoPattern = @"^[0-9+\-\s]{8,20}$";
    public const string NombrePersonaPattern = @"^[\p{L}\s'.\-]{2,120}$";
    public const string PlacaPattern = @"^[A-Za-z0-9\-]{4,15}$";
    public const string NombreUsuarioPattern = @"^[a-zA-Z0-9._\-]{3,50}$";
    public const string CodigoCaiPattern = @"^[A-Za-z0-9\-]{6,100}$";

    [GeneratedRegex(DniPattern, RegexOptions.CultureInvariant)]
    public static partial Regex DniRegex();

    [GeneratedRegex(RtnPattern, RegexOptions.CultureInvariant)]
    public static partial Regex RtnRegex();

    [GeneratedRegex(TelefonoPattern, RegexOptions.CultureInvariant)]
    public static partial Regex TelefonoRegex();

    [GeneratedRegex(NombrePersonaPattern, RegexOptions.CultureInvariant)]
    public static partial Regex NombrePersonaRegex();

    [GeneratedRegex(PlacaPattern, RegexOptions.CultureInvariant)]
    public static partial Regex PlacaRegex();

    // Detecta secuencias típicas de SQL Injection y payloads de inyección de comandos/HTML.
    [GeneratedRegex(
        @"(--|/\*|\*/|;\s*(drop|delete|insert|update|alter|create|truncate|exec|execute|declare|merge)\b|\bunion\s+(all\s+)?select\b|\bxp_\w+|\bsp_\w+|'\s*(or|and)\s*['\d]+\s*=\s*['\d]+|\bwaitfor\s+delay\b|\bchar\s*\(\s*\d+\s*\))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    public static partial Regex SqlInjectionRegex();

    [GeneratedRegex(
        @"(<\s*/?\s*(script|iframe|object|embed|svg|img|style|link|meta)\b|javascript\s*:|vbscript\s*:|on(error|load|click|mouseover|focus)\s*=)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    public static partial Regex HtmlScriptRegex();

    public static bool ContieneCaracteresControl(string valor)
    {
        foreach (var ch in valor)
        {
            if (char.IsControl(ch) && ch is not '\r' and not '\n' and not '\t')
                return true;
        }
        return false;
    }

    public static bool EsTextoSeguro(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
            return true;

        if (ContieneCaracteresControl(valor))
            return false;

        if (SqlInjectionRegex().IsMatch(valor))
            return false;

        if (HtmlScriptRegex().IsMatch(valor))
            return false;

        return true;
    }

    public static string NormalizarEspacios(string valor)
    {
        var limpio = valor.Trim();
        if (limpio.Length == 0)
            return limpio;

        return EspaciosMultiplesRegex().Replace(limpio, " ");
    }

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EspaciosMultiplesRegex();
}

