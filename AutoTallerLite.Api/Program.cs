using System.Text.Json.Serialization;
using AutoTallerLite.Api.Filters;
using AutoTallerLite.Api.Hosting;
using AutoTallerLite.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var crearAdmin = args is ["--crear-admin"];
var builder = WebApplication.CreateBuilder(crearAdmin ? [] : args);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<SanitizacionYSeguridadFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddTallerApiCoreServices(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddTallerJwtBearer(builder.Configuration);

builder.Services.AddAuthorization();
builder.Services.AddTallerOpenApi();

var app = builder.Build();

if (crearAdmin)
{
    Environment.ExitCode = await AdminSetup.RunAsync(app);
    await app.DisposeAsync();
    return;
}

await app.InicializarBaseDatosAsync();

app.MapTallerSwaggerUi();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
