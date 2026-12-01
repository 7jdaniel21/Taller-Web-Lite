using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTallerLite.Migrations
{
    /// <inheritdoc />
    public partial class SeedAdministrador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Administrador inicial: admin / AutoTaller2026!
            // El hash se generó una sola vez con PasswordHasher<Usuario>.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Usuarios] WHERE [NombreUsuario] = N'admin')
                BEGIN
                    UPDATE [Usuarios]
                    SET [PasswordHash] = N'AQAAAAIAAYagAAAAEFvF45VyusCQ1mh05QA3BhQ5c/f+pPJLpYZniBZN8vOsAACEBPEGbDJt1aItjOXdLQ==',
                        [Rol] = N'Administrador'
                    WHERE [NombreUsuario] = N'admin';
                END
                ELSE
                BEGIN
                    INSERT INTO [Usuarios] ([NombreUsuario], [PasswordHash], [Rol])
                    VALUES (N'admin', N'AQAAAAIAAYagAAAAEFvF45VyusCQ1mh05QA3BhQ5c/f+pPJLpYZniBZN8vOsAACEBPEGbDJt1aItjOXdLQ==', N'Administrador');
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM [Usuarios]
                WHERE [NombreUsuario] = N'admin'
                  AND [PasswordHash] = N'AQAAAAIAAYagAAAAEFvF45VyusCQ1mh05QA3BhQ5c/f+pPJLpYZniBZN8vOsAACEBPEGbDJt1aItjOXdLQ==';
                """);
        }
    }
}
