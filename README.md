# AutoTaller Lite (`Taller-Web-Lite`)

Sistema web para la administración operativa de un taller mecánico pequeño o mediano: recepción de clientes y vehículos, gestión de mecánicos, órdenes de trabajo, catálogo y desglose de servicios, seguimiento técnico (historial cronológico de estados, inspecciones, evidencias y observaciones), control administrativo de autorizaciones **CAI** y emisión/impresión de facturas en Lempiras (`HNL`).

---

## Arquitectura de la solución (`AutoTallerLite.slnx`)

La solución está desarrollada sobre **.NET 10** y dividida en tres proyectos:

| Proyecto | Responsabilidad | URL local (HTTPS) |
| --- | --- | --- |
| `AutoTallerLite.Shared` | Modelos de dominio de las **14 tablas** y contratos DTO compartidos (`ApiContracts`). | Biblioteca de clases |
| `AutoTallerLite.Api` | API REST protegida con **JWT Bearer**, Entity Framework Core, SQL Server y documentación **OpenAPI / Swagger**. | `https://localhost:7202` (`/swagger`) |
| `AutoTallerLite.Web` | Cliente web **ASP.NET Core MVC** con autenticación por cookie segura, reenvío automático de JWT, Bootstrap 5 y consultas dinámicas por AJAX JSON. | `https://localhost:7201` |

---

## Base de datos y credenciales iniciales

1. Configura `ConnectionStrings:DefaultConnection` en `AutoTallerLite.Api/appsettings.json` apuntando a tu instancia local de **SQL Server** (por defecto `AutoTallerLiteDB`).
2. Aplica las migraciones de Entity Framework Core sobre el proyecto API:

```powershell
dotnet ef database update --project AutoTallerLite.Api --startup-project AutoTallerLite.Api
```

> En la Consola del Administrador de paquetes de Visual Studio selecciona **`AutoTallerLite.Api`** como proyecto predeterminado y ejecuta `Update-Database`.

La migración `SeedAdministrador` y el seed inicial de portales dejan listas tres cuentas para pruebas locales:

| Usuario | Contraseña | Rol | Portal |
| --- | --- | --- | --- |
| `admin` | `AutoTaller2026!` | `Administrador` | Administración completa, asignación de roles y gestor File Browser |
| `mecanico` | `Mecanico2026!` | `Mecanico` | Portal del mecánico (órdenes asignadas, estados, inspecciones y subida de evidencias) |
| `cliente` | `Cliente2026!` | `Cliente` | Portal del cliente (timeline de progreso, evidencias y facturas) |

> Estas credenciales son exclusivamente para el entorno académico/local. En producción deben actualizarse desde la opción **Cambiar contraseña** del menú lateral.

---

## Ejecutar la aplicación

### Opción 1 — Visual Studio (Inicio múltiple)
Selecciona el perfil de inicio múltiple configurado en la solución (`AutoTallerLite.Api` + `AutoTallerLite.Web`) y presiona **F5** / **Iniciar**.

### Opción 2 — Línea de comandos (dos terminales PowerShell)

Terminal 1 (`AutoTallerLite.Api`):
```powershell
dotnet run --project AutoTallerLite.Api --launch-profile https
```

Terminal 2 (`AutoTallerLite.Web`):
```powershell
dotnet run --project AutoTallerLite.Web --launch-profile https
```

- **Aplicación Web MVC:** `https://localhost:7201`
- **Swagger UI de la API:** `https://localhost:7202/swagger`

---

## Módulos implementados

- **Panel de inicio (`Dashboard`):** KPIs en tiempo real de órdenes por estado, flota/clientes, catálogo/seguimiento, facturas emitidas, vigencia de CAI e inspecciones recientes.
- **Clientes, Vehículos y Mecánicos:** CRUD completo con búsquedas dinámicas AJAX, validación de placa única (`RN-01`), protección de integridad referencial (`RN-08`) y creación directa de órdenes desde el padrón vehicular.
- **Catálogo de Servicios y Órdenes de Trabajo:** Asignación de vehículo y mecánico (`RN-02`), desglose de múltiples servicios en `OrdenServicios` con sincronización automática del costo estimado (`RN-04`, `RN-05`) y control de estados (`Pendiente`, `En proceso`, `Finalizada`).
- **Seguimiento Técnico:**
  - **Historial de estados (`RF-16`, `RF-17`):** Registro automático y tabla cronológica de transiciones con fecha y observación en el detalle de cada orden.
  - **Inspecciones y Evidencias (`RF-18`, `RF-19`, `RN-06`):** Registro de kilometraje, condición de ingreso y adjunto/referencia de fotografías o PDFs almacenando únicamente la ruta y metadatos en SQL Server.
  - **Observaciones (`RF-20`):** Bitácora fechada de diagnósticos y avances por orden.
- **Autorizaciones CAI y Facturación (`RF-21` a `RF-26`, `RN-09` a `RN-13`):** Control de código CAI único, establecimiento, punto de emisión, rango autorizado, fecha límite y agotamiento automático; emisión de facturas desde órdenes finalizadas con cálculo de descuentos e ISV (15%), vista limpia de impresión y anulación administrativa conservando la trazabilidad histórica.
- **Panel de Usuarios y Asignación de Roles:** Creación, edición, activación/desactivación y vinculación de cuentas de `Administrador`, `Mecanico` y `Cliente` con sus perfiles correspondientes.
- **Portal del Mecánico:** Vista enfocada en sus órdenes asignadas con barra de avance, cambio de estado, registro de inspecciones/observaciones y carga directa de evidencias fotográficas o PDF por etapa.
- **Portal del Cliente con Timeline y Evidencias:** Consulta en tiempo real del progreso de sus vehículos mediante stepper visual de 4 etapas, galería de evidencias subidas por el taller, línea de tiempo cronológica unificada y descarga/impresión de sus facturas.
- **Gestor Documental listo para File Browser (Open Source):** Almacenamiento híbrido (`Local` estructurado por orden + cliente API REST de [File Browser](https://filebrowser.org/)) con proxy autenticado por rol, `docker-compose.filebrowser.yml` y guía en [docs/filebrowser-setup.md](docs/filebrowser-setup.md).

---

## Documentación y guías

- **Sprint 1 (Requisitos y diseño de órdenes/facturación):** [docs/sprint1/requisitos-ordenes-facturacion.md](docs/sprint1/requisitos-ordenes-facturacion.md)
- **Sprint 4 (Matriz de validación E2E y guía de demostración):** [docs/sprint4/validacion-y-guia-demo.md](docs/sprint4/validacion-y-guia-demo.md)
- **Integración con File Browser (Open Source):** [docs/filebrowser-setup.md](docs/filebrowser-setup.md)
- **Despliegue gratuito en MonsterASP.NET (Plan Free):** [docs/despliegue-monsterasp.md](docs/despliegue-monsterasp.md)

---

## Crear un administrador manualmente (opcional)

Solo si la tabla `Usuarios` estuviera vacía y no se hubiera aplicado la migración del seed:

```powershell
$credencial = Get-Credential -Message 'Credenciales del administrador de AutoTaller Lite'
$env:AdminSetup__Username = $credencial.UserName
$env:AdminSetup__Password = $credencial.GetNetworkCredential().Password
try {
    dotnet run --project AutoTallerLite.Api --launch-profile https -- --crear-admin
} finally {
    Remove-Item Env:AdminSetup__Username, Env:AdminSetup__Password
    Remove-Variable credencial
}
```
