using AutoTallerLite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Data;

internal static class AdminSetup
{
    public static async Task<int> RunAsync(WebApplication app)
    {
        var nombre = app.Configuration["AdminSetup:Username"]?.Trim();
        var password = app.Configuration["AdminSetup:Password"];

        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 50 ||
            string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 256)
        {
            Console.Error.WriteLine("Configura un usuario de hasta 50 caracteres y una contraseña de 12 a 256 caracteres.");
            return 1;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

        var strategy = db.Database.CreateExecutionStrategy();
        var creado = await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();

            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (await db.Usuarios.AnyAsync())
            {
                return false;
            }

            var admin = new Usuario { NombreUsuario = nombre, Rol = Usuario.RolAdministrador };
            admin.PasswordHash = hasher.HashPassword(admin, password);
            db.Usuarios.Add(admin);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        });

        if (!creado)
        {
            Console.Error.WriteLine("Ya hay un usuario registrado.");
            return 1;
        }

        Console.WriteLine("Administrador creado.");
        return 0;
    }
}
