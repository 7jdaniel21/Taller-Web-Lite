using AutoTallerLite.Api.Hosting;
using AutoTallerLite.ApiClients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

var hostearApiIntegrada = builder.Configuration.GetValue("Hosting:HostearApiIntegrada", true);
var forzarHttps = builder.Configuration.GetValue("Hosting:ForzarHttps", !builder.Environment.IsProduction());

// Persiste llaves de Data Protection en disco para evitar cierres de sesión cuando IIS recicla el App Pool.
var carpetaLlaves = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtectionKeys");
Directory.CreateDirectory(carpetaLlaves);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(carpetaLlaves))
    .SetApplicationName("AutoTallerLite");

var mvcBuilder = builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    if (hostearApiIntegrada)
    {
        options.Conventions.Add(new IgnoreAntiforgeryForApiConvention());
    }
});

if (hostearApiIntegrada)
{
    mvcBuilder.AddTallerApiControllersPart();
    builder.Services.AddTallerApiCoreServices(builder.Configuration);
    builder.Services.AddTallerOpenApi();
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<JwtBearerForwardingHandler>();

var apiBaseUrlConfig = builder.Configuration["ApiSettings:BaseUrl"]?.Trim();
var apiBaseUrl = hostearApiIntegrada &&
                 (string.IsNullOrWhiteSpace(apiBaseUrlConfig) ||
                  string.Equals(apiBaseUrlConfig, "auto", StringComparison.OrdinalIgnoreCase))
    ? $"http://{JwtBearerForwardingHandler.AutoSelfHost}/"
    : (string.IsNullOrWhiteSpace(apiBaseUrlConfig) ? "https://localhost:7202/" : apiBaseUrlConfig.TrimEnd('/') + "/");

builder.Services.AddHttpClient<TallerApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
.AddHttpMessageHandler<JwtBearerForwardingHandler>();

if (hostearApiIntegrada)
{
    const string smartScheme = "SmartAuth";
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = smartScheme;
        options.DefaultAuthenticateScheme = smartScheme;
        options.DefaultChallengeScheme = smartScheme;
        options.DefaultForbidScheme = smartScheme;
    })
    .AddPolicyScheme(smartScheme, "Cookie para MVC y JWT Bearer para /api", options =>
    {
        options.ForwardDefaultSelector = context =>
            context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                ? JwtBearerDefaults.AuthenticationScheme
                : CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(ConfigurarCookie)
    .AddTallerJwtBearer(builder.Configuration);
}
else
{
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(ConfigurarCookie);
}

builder.Services.AddAuthorization();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

var app = builder.Build();

if (hostearApiIntegrada)
{
    await app.InicializarBaseDatosAsync();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseWhen(
        context => context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase),
        apiApp => apiApp.UseExceptionHandler(errApp => errApp.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error interno en el servidor API."
            });
        })));

    app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase),
        webApp => webApp.UseExceptionHandler("/Home/Error"));

    if (forzarHttps)
    {
        app.UseHsts();
    }
}

if (forzarHttps)
{
    app.UseHttpsRedirection();
}

if (hostearApiIntegrada)
{
    app.MapTallerSwaggerUi();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

if (hostearApiIntegrada)
{
    app.MapControllers();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static void ConfigurarCookie(CookieAuthenticationOptions options)
{
    options.LoginPath = "/Cuenta/Entrar";
    options.AccessDeniedPath = "/Cuenta/SinPermiso";
    options.Cookie.Name = "AutoTallerLite.Sesion";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // SameAsRequest permite operar por HTTP mientras se aprueba SSL en MonsterASP.NET
    // y automáticamente marca la cookie como Secure cuando llega por HTTPS.
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.Events = new CookieAuthenticationEvents
    {
        OnValidatePrincipal = async context =>
        {
            var token = context.Principal?.FindFirst(TallerClaimTypes.JwtAccessToken)?.Value;
            if (string.IsNullOrWhiteSpace(token))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }
    };
}
