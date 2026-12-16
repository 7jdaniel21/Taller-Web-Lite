using System.Text;
using System.Text.Json.Serialization;
using AutoTallerLite.Api.Controllers;
using AutoTallerLite.Api.Filters;
using AutoTallerLite.Api.Services;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace AutoTallerLite.Api.Hosting;

public static class TallerApiHostingExtensions
{
    public static IServiceCollection AddTallerApiCoreServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
        services.Configure<GestorDocumentalOptions>(
            configuration.GetSection(GestorDocumentalOptions.SectionName));
        services.AddHttpClient<IGestorDocumentalService, GestorDocumentalHibridoService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<OrdenSeguimientoBuilder>();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

        return services;
    }

    public static AuthenticationBuilder AddTallerJwtBearer(
        this AuthenticationBuilder authBuilder,
        IConfiguration configuration)
    {
        var jwtKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta configurar Jwt:Key en appsettings.json.");
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "AutoTallerLite.Api";
        var jwtAudience = configuration["Jwt:Audience"] ?? "AutoTallerLite.Web";

        return authBuilder.AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,
                ValidateAudience = true,
                ValidAudience = jwtAudience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });
    }

    public static IServiceCollection AddTallerOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "AutoTaller Lite API";
                document.Info.Version = "v1";
                document.Info.Description = "API REST de AutoTaller Lite protegida con JWT Bearer.";
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Pega el token JWT devuelto por POST /api/auth/login."
                };
                document.Security =
                [
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    }
                ];
                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static IMvcBuilder AddTallerApiControllersPart(this IMvcBuilder mvcBuilder)
    {
        return mvcBuilder
            .AddApplicationPart(typeof(AuthApiController).Assembly)
            .AddMvcOptions(options =>
            {
                options.Filters.Add<SanitizacionYSeguridadFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
            });
    }

    public static WebApplication MapTallerSwaggerUi(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "AutoTaller Lite API v1");
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "AutoTaller Lite API";
        });
        return app;
    }

    public static async Task InicializarBaseDatosAsync(this WebApplication app)
    {
        var autoMigrate = app.Configuration.GetValue("Database:AutoMigrateOnStartup", false);
        if (autoMigrate)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.MigrateAsync();
                app.Logger.LogInformation("Migraciones de Entity Framework aplicadas correctamente.");
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Error al aplicar migraciones automáticas al iniciar la aplicación.");
            }
        }

        await DemoAccountsSeed.EnsureDemoAccountsAsync(app);
    }
}

/// <summary>
/// Permite que los controladores marcados con [ApiController] (rutas /api/* con JWT)
/// no exijan token Antiforgery de formularios MVC, manteniendo la protección CSRF en toda la Web.
/// </summary>
public sealed class IgnoreAntiforgeryForApiConvention : IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        var esApi = controller.Attributes.OfType<ApiControllerAttribute>().Any();
        if (esApi)
        {
            controller.Filters.Add(new IgnoreAntiforgeryTokenAttribute());
        }
    }
}

