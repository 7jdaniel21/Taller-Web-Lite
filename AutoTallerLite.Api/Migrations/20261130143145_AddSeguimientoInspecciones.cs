using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTallerLite.Migrations
{
    /// <inheritdoc />
    public partial class AddSeguimientoInspecciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistorialEstados",
                columns: table => new
                {
                    HistorialId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCambio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialEstados", x => x.HistorialId);
                    table.ForeignKey(
                        name: "FK_HistorialEstados_OrdenesTrabajo_OrdenId",
                        column: x => x.OrdenId,
                        principalTable: "OrdenesTrabajo",
                        principalColumn: "OrdenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inspecciones",
                columns: table => new
                {
                    InspeccionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kilometraje = table.Column<int>(type: "int", nullable: false),
                    CondicionGeneral = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inspecciones", x => x.InspeccionId);
                    table.ForeignKey(
                        name: "FK_Inspecciones_OrdenesTrabajo_OrdenId",
                        column: x => x.OrdenId,
                        principalTable: "OrdenesTrabajo",
                        principalColumn: "OrdenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ObservacionesOrden",
                columns: table => new
                {
                    ObservacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObservacionesOrden", x => x.ObservacionId);
                    table.ForeignKey(
                        name: "FK_ObservacionesOrden_OrdenesTrabajo_OrdenId",
                        column: x => x.OrdenId,
                        principalTable: "OrdenesTrabajo",
                        principalColumn: "OrdenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EvidenciasInspeccion",
                columns: table => new
                {
                    EvidenciaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InspeccionId = table.Column<int>(type: "int", nullable: false),
                    RutaArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenciasInspeccion", x => x.EvidenciaId);
                    table.ForeignKey(
                        name: "FK_EvidenciasInspeccion_Inspecciones_InspeccionId",
                        column: x => x.InspeccionId,
                        principalTable: "Inspecciones",
                        principalColumn: "InspeccionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvidenciasInspeccion_InspeccionId",
                table: "EvidenciasInspeccion",
                column: "InspeccionId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialEstados_OrdenId",
                table: "HistorialEstados",
                column: "OrdenId");

            migrationBuilder.CreateIndex(
                name: "IX_Inspecciones_OrdenId",
                table: "Inspecciones",
                column: "OrdenId");

            migrationBuilder.CreateIndex(
                name: "IX_ObservacionesOrden_OrdenId",
                table: "ObservacionesOrden",
                column: "OrdenId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvidenciasInspeccion");

            migrationBuilder.DropTable(
                name: "HistorialEstados");

            migrationBuilder.DropTable(
                name: "ObservacionesOrden");

            migrationBuilder.DropTable(
                name: "Inspecciones");
        }
    }
}
