using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTallerLite.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesPortalesYEvidencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "Usuarios",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "ClienteId",
                table: "Usuarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "Usuarios",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETDATE()");

            migrationBuilder.AddColumn<int>(
                name: "MecanicoId",
                table: "Usuarios",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "InspeccionId",
                table: "EvidenciasInspeccion",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Etapa",
                table: "EvidenciasInspeccion",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "En proceso");

            migrationBuilder.AddColumn<string>(
                name: "NombreOriginal",
                table: "EvidenciasInspeccion",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrdenId",
                table: "EvidenciasInspeccion",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProveedorAlmacenamiento",
                table: "EvidenciasInspeccion",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Local");

            migrationBuilder.AddColumn<int>(
                name: "SubidoPorUsuarioId",
                table: "EvidenciasInspeccion",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoContenido",
                table: "EvidenciasInspeccion",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_ClienteId",
                table: "Usuarios",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_MecanicoId",
                table: "Usuarios",
                column: "MecanicoId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvidenciasInspeccion_OrdenId",
                table: "EvidenciasInspeccion",
                column: "OrdenId");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenciasInspeccion_SubidoPorUsuarioId",
                table: "EvidenciasInspeccion",
                column: "SubidoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvidenciasInspeccion_OrdenesTrabajo_OrdenId",
                table: "EvidenciasInspeccion",
                column: "OrdenId",
                principalTable: "OrdenesTrabajo",
                principalColumn: "OrdenId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EvidenciasInspeccion_Usuarios_SubidoPorUsuarioId",
                table: "EvidenciasInspeccion",
                column: "SubidoPorUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Clientes_ClienteId",
                table: "Usuarios",
                column: "ClienteId",
                principalTable: "Clientes",
                principalColumn: "ClienteId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Mecanicos_MecanicoId",
                table: "Usuarios",
                column: "MecanicoId",
                principalTable: "Mecanicos",
                principalColumn: "MecanicoId",
                onDelete: ReferentialAction.SetNull);

            // Rellenar OrdenId y proveedor en evidencias existentes registradas en Sprints anteriores.
            migrationBuilder.Sql("""
                UPDATE e
                SET e.[OrdenId] = i.[OrdenId],
                    e.[Etapa] = N'Recepción',
                    e.[ProveedorAlmacenamiento] = CASE
                        WHEN e.[RutaArchivo] LIKE N'http://%' OR e.[RutaArchivo] LIKE N'https://%' THEN N'Referencia'
                        ELSE N'Local'
                    END
                FROM [EvidenciasInspeccion] e
                INNER JOIN [Inspecciones] i ON e.[InspeccionId] = i.[InspeccionId]
                WHERE e.[OrdenId] IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EvidenciasInspeccion_OrdenesTrabajo_OrdenId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropForeignKey(
                name: "FK_EvidenciasInspeccion_Usuarios_SubidoPorUsuarioId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Clientes_ClienteId",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Mecanicos_MecanicoId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_ClienteId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_MecanicoId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_EvidenciasInspeccion_OrdenId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropIndex(
                name: "IX_EvidenciasInspeccion_SubidoPorUsuarioId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "ClienteId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "MecanicoId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Etapa",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "NombreOriginal",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "OrdenId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "ProveedorAlmacenamiento",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "SubidoPorUsuarioId",
                table: "EvidenciasInspeccion");

            migrationBuilder.DropColumn(
                name: "TipoContenido",
                table: "EvidenciasInspeccion");

            migrationBuilder.AlterColumn<int>(
                name: "InspeccionId",
                table: "EvidenciasInspeccion",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
