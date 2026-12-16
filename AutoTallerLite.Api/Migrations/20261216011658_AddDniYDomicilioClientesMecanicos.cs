using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTallerLite.Migrations
{
    /// <inheritdoc />
    public partial class AddDniYDomicilioClientesMecanicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Garantiza columnas previas si alguna BD no las tenía registradas en el snapshot
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Mecanicos', 'Correo') IS NULL
    ALTER TABLE [dbo].[Mecanicos] ADD [Correo] nvarchar(160) NULL;

IF COL_LENGTH('dbo.Mecanicos', 'Especialidad') IS NULL
    ALTER TABLE [dbo].[Mecanicos] ADD [Especialidad] nvarchar(120) NULL;

IF COL_LENGTH('dbo.Clientes', 'Ciudad') IS NULL
    ALTER TABLE [dbo].[Clientes] ADD [Ciudad] nvarchar(100) NULL;

IF COL_LENGTH('dbo.Clientes', 'Direccion') IS NULL
    ALTER TABLE [dbo].[Clientes] ADD [Direccion] nvarchar(250) NULL;

IF COL_LENGTH('dbo.Mecanicos', 'DNI') IS NULL
    ALTER TABLE [dbo].[Mecanicos] ADD [DNI] nvarchar(13) NULL;

IF COL_LENGTH('dbo.Mecanicos', 'Domicilio') IS NULL
    ALTER TABLE [dbo].[Mecanicos] ADD [Domicilio] nvarchar(250) NULL;

IF COL_LENGTH('dbo.Clientes', 'DNI') IS NULL
    ALTER TABLE [dbo].[Clientes] ADD [DNI] nvarchar(13) NULL;
");

            // Asigna DNI ficticios válidos de 13 dígitos y domicilio por defecto a registros ya existentes
            migrationBuilder.Sql(@"
UPDATE [dbo].[Clientes]
SET [DNI] = '08011990' + RIGHT('00000' + CAST([ClienteId] AS varchar(5)), 5)
WHERE [DNI] IS NULL OR LEN(LTRIM(RTRIM([DNI]))) <> 13;

UPDATE [dbo].[Clientes]
SET [Direccion] = N'Pendiente de actualizar'
WHERE [Direccion] IS NULL OR LTRIM(RTRIM([Direccion])) = N'';

UPDATE [dbo].[Mecanicos]
SET [DNI] = '08011985' + RIGHT('00000' + CAST([MecanicoId] AS varchar(5)), 5)
WHERE [DNI] IS NULL OR LEN(LTRIM(RTRIM([DNI]))) <> 13;

UPDATE [dbo].[Mecanicos]
SET [Domicilio] = N'Pendiente de actualizar'
WHERE [Domicilio] IS NULL OR LTRIM(RTRIM([Domicilio])) = N'';
");

            migrationBuilder.Sql(@"
ALTER TABLE [dbo].[Clientes] ALTER COLUMN [DNI] nvarchar(13) NOT NULL;
ALTER TABLE [dbo].[Clientes] ALTER COLUMN [Direccion] nvarchar(250) NOT NULL;
ALTER TABLE [dbo].[Mecanicos] ALTER COLUMN [DNI] nvarchar(13) NOT NULL;
ALTER TABLE [dbo].[Mecanicos] ALTER COLUMN [Domicilio] nvarchar(250) NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_DNI' AND object_id = OBJECT_ID('dbo.Clientes'))
    CREATE UNIQUE INDEX [IX_Clientes_DNI] ON [dbo].[Clientes] ([DNI]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Mecanicos_DNI' AND object_id = OBJECT_ID('dbo.Mecanicos'))
    CREATE UNIQUE INDEX [IX_Mecanicos_DNI] ON [dbo].[Mecanicos] ([DNI]);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Mecanicos_DNI' AND object_id = OBJECT_ID('dbo.Mecanicos'))
    DROP INDEX [IX_Mecanicos_DNI] ON [dbo].[Mecanicos];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_DNI' AND object_id = OBJECT_ID('dbo.Clientes'))
    DROP INDEX [IX_Clientes_DNI] ON [dbo].[Clientes];

IF COL_LENGTH('dbo.Mecanicos', 'DNI') IS NOT NULL
    ALTER TABLE [dbo].[Mecanicos] DROP COLUMN [DNI];

IF COL_LENGTH('dbo.Mecanicos', 'Domicilio') IS NOT NULL
    ALTER TABLE [dbo].[Mecanicos] DROP COLUMN [Domicilio];

IF COL_LENGTH('dbo.Clientes', 'DNI') IS NOT NULL
    ALTER TABLE [dbo].[Clientes] DROP COLUMN [DNI];

IF COL_LENGTH('dbo.Clientes', 'Direccion') IS NOT NULL
    ALTER TABLE [dbo].[Clientes] ALTER COLUMN [Direccion] nvarchar(250) NULL;
");
        }
    }
}
