using System.Collections;
using System.Reflection;
using AutoTallerLite.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AutoTallerLite.Api.Filters;

/// <summary>
/// Filtro global reutilizable para todos los controladores [ApiController]:
/// 1) Normaliza (Trim) cadenas entrantes en DTOs (respetando campos de contraseña).
/// 2) Valida parámetros de consulta y texto contra secuencias sospechosas de SQLi/XSS y longitudes abusivas.
/// </summary>
public sealed class SanitizacionYSeguridadFilter : IActionFilter
{
    private const int MaxQueryLength = 150;

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var esApi = context.ActionDescriptor.EndpointMetadata.OfType<ApiControllerAttribute>().Any();
        if (!esApi)
            return;

        // 1. Validar parámetros de query string (q, estado, busqueda, etc.)
        foreach (var (clave, valores) in context.HttpContext.Request.Query)
        {
            foreach (var valor in valores)
            {
                if (string.IsNullOrEmpty(valor))
                    continue;

                if (valor.Length > MaxQueryLength)
                {
                    context.ModelState.AddModelError(clave, $"El parámetro de consulta '{clave}' excede la longitud máxima permitida.");
                    continue;
                }

                if (!ValidationPatterns.EsTextoSeguro(valor))
                {
                    context.ModelState.AddModelError(clave, $"El parámetro de consulta '{clave}' contiene secuencias no permitidas.");
                }
            }
        }

        // 2. Sanitizar (Trim) propiedades string de los DTOs entrantes
        foreach (var (_, argumento) in context.ActionArguments)
        {
            if (argumento is null)
                continue;

            SanitizarObjeto(argumento, profundidad: 0);
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState));
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    private static void SanitizarObjeto(object instancia, int profundidad)
    {
        if (profundidad > 3)
            return;

        var tipo = instancia.GetType();
        if (tipo == typeof(string) || tipo.IsPrimitive || tipo.IsEnum || tipo == typeof(DateTime) || tipo == typeof(decimal))
            return;

        if (instancia is IEnumerable coleccion && tipo != typeof(string))
        {
            foreach (var item in coleccion)
            {
                if (item is not null)
                    SanitizarObjeto(item, profundidad + 1);
            }
            return;
        }

        foreach (var prop in tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead || !prop.CanWrite || prop.GetIndexParameters().Length > 0)
                continue;

            // No alterar contraseñas
            if (prop.Name.Contains("Password", StringComparison.OrdinalIgnoreCase))
                continue;

            if (prop.PropertyType == typeof(string))
            {
                if (prop.GetValue(instancia) is string texto)
                {
                    var trimmed = texto.Trim();
                    if (!ReferenceEquals(texto, trimmed) && texto != trimmed)
                    {
                        prop.SetValue(instancia, trimmed);
                    }
                }
            }
            else if (!prop.PropertyType.IsValueType)
            {
                var valorHijo = prop.GetValue(instancia);
                if (valorHijo is not null)
                    SanitizarObjeto(valorHijo, profundidad + 1);
            }
        }
    }
}

