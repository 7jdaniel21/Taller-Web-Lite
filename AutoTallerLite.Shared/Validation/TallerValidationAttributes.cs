using System.ComponentModel.DataAnnotations;

namespace AutoTallerLite.Validation;

/// <summary>
/// Valida DNI hondureño de exactamente 13 dígitos numéricos sin letras ni guiones.
/// Al heredar de RegularExpressionAttribute genera automáticamente validación cliente (jQuery Unobtrusive).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class DniHondurasAttribute : RegularExpressionAttribute
{
    public DniHondurasAttribute() : base(ValidationPatterns.DniPattern)
    {
        ErrorMessage = "El DNI debe contener exactamente 13 dígitos numéricos (sin espacios ni guiones).";
    }
}

/// <summary>
/// Valida RTN hondureño de exactamente 14 dígitos numéricos cuando se proporciona.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class RtnHondurasAttribute : RegularExpressionAttribute
{
    public RtnHondurasAttribute() : base(ValidationPatterns.RtnPattern)
    {
        ErrorMessage = "El RTN debe contener exactamente 14 dígitos numéricos (sin espacios ni guiones).";
    }
}

/// <summary>
/// Valida que un nombre de persona contenga únicamente letras, espacios y signos válidos (sin números).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NombrePersonaAttribute : RegularExpressionAttribute
{
    public NombrePersonaAttribute() : base(ValidationPatterns.NombrePersonaPattern)
    {
        ErrorMessage = "Ingresa un nombre válido (solo letras y espacios, sin números ni símbolos).";
    }
}

/// <summary>
/// Valida que una placa vehicular contenga solo letras, números y guion (4 a 15 caracteres).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PlacaVehiculoAttribute : RegularExpressionAttribute
{
    public PlacaVehiculoAttribute() : base(ValidationPatterns.PlacaPattern)
    {
        ErrorMessage = "La placa solo puede contener letras, números y guion (entre 4 y 15 caracteres).";
    }
}

/// <summary>
/// Valida que un nombre de usuario sea alfanumérico seguro.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NombreUsuarioValidoAttribute : RegularExpressionAttribute
{
    public NombreUsuarioValidoAttribute() : base(ValidationPatterns.NombreUsuarioPattern)
    {
        ErrorMessage = "El nombre de usuario solo puede incluir letras, números, punto, guion y guion bajo (3 a 50 caracteres).";
    }
}

/// <summary>
/// Valida cadenas compuestas únicamente por dígitos en un rango de longitud dado.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class SoloDigitosAttribute : RegularExpressionAttribute
{
    public SoloDigitosAttribute(int minDigitos, int maxDigitos)
        : base($@"^\d{{{minDigitos},{maxDigitos}}}$")
    {
        ErrorMessage = minDigitos == maxDigitos
            ? $"Este campo debe contener exactamente {minDigitos} dígitos numéricos."
            : $"Este campo debe contener entre {minDigitos} y {maxDigitos} dígitos numéricos.";
    }
}

/// <summary>
/// Valida teléfonos numéricos (solo dígitos, +, - y espacios) con al menos 8 dígitos reales.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class TelefonoValidoAttribute : ValidationAttribute
{
    public TelefonoValidoAttribute()
    {
        ErrorMessage = "Ingresa un teléfono válido de al menos 8 dígitos (solo números, +, - o espacios).";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
            return ValidationResult.Success;

        if (value is not string texto || string.IsNullOrWhiteSpace(texto))
            return ValidationResult.Success;

        var limpio = texto.Trim();
        if (!ValidationPatterns.TelefonoRegex().IsMatch(limpio))
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

        var cantidadDigitos = limpio.Count(char.IsDigit);
        if (cantidadDigitos < 8 || cantidadDigitos > 15)
            return new ValidationResult("El teléfono debe contener entre 8 y 15 dígitos numéricos.");

        return ValidationResult.Success;
    }
}

/// <summary>
/// Defensa en profundidad anti-GIGO, anti-SQLi y anti-XSS para campos de texto libre.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class TextoSeguroAttribute : ValidationAttribute
{
    public TextoSeguroAttribute()
    {
        ErrorMessage = "El campo contiene caracteres o secuencias no permitidas.";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
            return ValidationResult.Success;

        if (value is not string texto || string.IsNullOrEmpty(texto))
            return ValidationResult.Success;

        if (!ValidationPatterns.EsTextoSeguro(texto))
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

        return ValidationResult.Success;
    }
}

