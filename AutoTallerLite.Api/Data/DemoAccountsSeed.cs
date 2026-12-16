using AutoTallerLite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Data;

internal static class DemoAccountsSeed
{
    public static async Task EnsureDemoAccountsAsync(WebApplication app)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

            if (!await db.Database.CanConnectAsync())
                return;

            // Asegura cuentas demo para los portales de Mecánico y Cliente si no existen todavía.
            if (!await db.Usuarios.AnyAsync(u => u.NombreUsuario == "mecanico"))
            {
                var mecanicoId = await db.OrdenesTrabajo
                    .OrderByDescending(o => o.OrdenId)
                    .Select(o => (int?)o.MecanicoId)
                    .FirstOrDefaultAsync()
                    ?? await db.Mecanicos
                        .OrderBy(m => m.MecanicoId)
                        .Select(m => (int?)m.MecanicoId)
                        .FirstOrDefaultAsync();

                if (mecanicoId is null)
                {
                    var nuevoMecanico = new Mecanico
                    {
                        DNI = "0801198500001",
                        Nombre = "Carlos Méndez",
                        Telefono = "9988-1122",
                        Domicilio = "Col. Kennedy, Tegucigalpa",
                        Especialidad = "Mecánica general"
                    };
                    db.Mecanicos.Add(nuevoMecanico);
                    await db.SaveChangesAsync();
                    mecanicoId = nuevoMecanico.MecanicoId;
                }

                var userMecanico = new Usuario
                {
                    NombreUsuario = "mecanico",
                    Rol = Usuario.RolMecanico,
                    Activo = true,
                    MecanicoId = mecanicoId,
                    FechaCreacion = DateTime.Now
                };
                userMecanico.PasswordHash = hasher.HashPassword(userMecanico, "Mecanico2026!");
                db.Usuarios.Add(userMecanico);
                await db.SaveChangesAsync();
            }

            if (!await db.Usuarios.AnyAsync(u => u.NombreUsuario == "cliente"))
            {
                var clienteId = await db.OrdenesTrabajo
                    .OrderByDescending(o => o.OrdenId)
                    .Select(o => (int?)o.Vehiculo.ClienteId)
                    .FirstOrDefaultAsync()
                    ?? await db.Clientes
                        .OrderBy(c => c.ClienteId)
                        .Select(c => (int?)c.ClienteId)
                        .FirstOrDefaultAsync();

                if (clienteId is null)
                {
                    var nuevoCliente = new Cliente
                    {
                        DNI = "0801199000001",
                        Nombre = "María López",
                        Telefono = "9876-5432",
                        Correo = "maria.lopez@autotaller.demo",
                        Direccion = "Col. Miraflores, Tegucigalpa",
                        Ciudad = "Tegucigalpa"
                    };
                    db.Clientes.Add(nuevoCliente);
                    await db.SaveChangesAsync();
                    clienteId = nuevoCliente.ClienteId;
                }

                var userCliente = new Usuario
                {
                    NombreUsuario = "cliente",
                    Rol = Usuario.RolCliente,
                    Activo = true,
                    ClienteId = clienteId,
                    FechaCreacion = DateTime.Now
                };
                userCliente.PasswordHash = hasher.HashPassword(userCliente, "Cliente2026!");
                db.Usuarios.Add(userCliente);
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "No se pudieron verificar/sembrar las cuentas demo iniciales (mecanico/cliente).");
        }
    }
}

