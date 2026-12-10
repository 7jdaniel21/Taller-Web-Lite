# Guía paso a paso: Desplegar AutoTaller Lite gratis en MonsterASP.NET (Plan Free)

Esta guía está pensada para alguien que **nunca ha desplegado un proyecto web**. Al terminar tendrás tu aplicación en vivo en internet con:

- **Aplicación Web MVC** (`https://tusitio.runasp.net/`): Panel Administrador, Panel de Usuarios y Roles, Portal del Mecánico y Portal del Cliente con Timeline y Evidencias.
- **API REST con JWT intacta** (`https://tusitio.runasp.net/api/...`).
- **Swagger UI** (`https://tusitio.runasp.net/swagger`).
- **Base de datos SQL Server gratuita (1 GB)** con las **14 tablas** creadas automáticamente.
- **Almacenamiento de evidencias** (fotos/PDFs) dentro de los **5 GB** incluidos del hosting.

> **Importante:** En **Desarrollo local** (Visual Studio), `AutoTallerLite.Web` y `AutoTallerLite.Api` siguen corriendo separados como siempre (`appsettings.Development.json`). Al publicar en **Producción**, el proyecto **`AutoTallerLite.Web`** se publica en **modo unificado** (`Hosting:HostearApiIntegrada = true`) para entrar en el único sitio web que incluye el Plan Free de MonsterASP.NET.

---

## Paso 1 — Crear tu cuenta gratuita en MonsterASP.NET

1. Entra a [https://www.monsterasp.net](https://www.monsterasp.net).
2. Haz clic en **Sign Up / Register** (no pide tarjeta de crédito para el plan Free).
3. Verifica tu correo electrónico e inicia sesión en el panel de control.

---

## Paso 2 — Crear el Sitio Web (.NET 10)

1. En el panel de MonsterASP.NET, ve a **Websites → Add New Website** (o **Create Free Website**).
2. Selecciona el **Plan Free**.
3. Elige el nombre de tu subdominio gratuito (por ejemplo: `autotallerlite.runasp.net`).
4. Verifica en la configuración del sitio que esté habilitado **ASP.NET Core / .NET 10** (In-Process).
5. Anota la URL que te asignó (ej. `http://autotallerlite.runasp.net`).

---

## Paso 3 — Crear la Base de Datos SQL Server gratuita

1. En el panel de MonsterASP.NET, ve a **Databases → Create Database**.
2. Selecciona el motor **MSSQL (SQL Server)** (Plan Free: 1 GB).
3. Define una contraseña segura para la base de datos y créala.
4. Abre los detalles de la base de datos recién creada y anota estos **4 datos**:
   - **Server / Host:** ej. `db12345.databaseasp.net`
   - **Database Name:** ej. `db12345`
   - **Username / User Id:** ej. `db12345`
   - **Password:** la contraseña que elegiste

---

## Paso 4 — Configurar `appsettings.Production.json`

1. En tu proyecto local, busca la plantilla:
   `AutoTallerLite.Web/appsettings.Production.example.json`
2. Crea una copia en la **misma carpeta** con el nombre exacto:
   `AutoTallerLite.Web/appsettings.Production.json`
   *(Este archivo ya está ignorado por `.gitignore`, así que tus contraseñas nunca se subirán a GitHub).*
3. Abre `AutoTallerLite.Web/appsettings.Production.json` y reemplaza los valores de MonsterASP.NET y tu clave JWT:

```json
{
  "Hosting": {
    "HostearApiIntegrada": true,
    "ForzarHttps": false
  },
  "Database": {
    "AutoMigrateOnStartup": true
  },
  "ApiSettings": {
    "BaseUrl": "auto"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=db12345.databaseasp.net;Database=db12345;User Id=db12345;Password=TU_PASSWORD_SQL;Encrypt=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Issuer": "AutoTallerLite.Api",
    "Audience": "AutoTallerLite.Web",
    "Key": "CAMBIA_ESTO_POR_UNA_FRASE_SECRETA_LARGA_Y_UNICA_MINIMO_48_CARACTERES!",
    "ExpirationHours": 8
  },
  "GestorDocumental": {
    "Proveedor": "Local",
    "RutaLocalBase": "Storage/filebrowser",
    "TamanoMaximoMb": 10,
    "FileBrowser": {
      "BaseUrl": "http://localhost:8085",
      "PublicUrl": "http://localhost:8085",
      "Usuario": "admin",
      "Password": "AutoTallerFB2026!",
      "CarpetaRaiz": "/evidencias",
      "FallbackALocalSiNoDisponible": true
    }
  }
}
```

> **¿Por qué `"ForzarHttps": false` al inicio?**  
> Porque MonsterASP.NET Free entrega primero tu sitio en `http://` y habilita `https://` después de solicitarlo por soporte (Paso 7). Una vez tengas HTTPS activo, cambiarás ese valor a `true`.

> **¿Por qué `"AutoMigrateOnStartup": true`?**  
> Para que en el primer arranque en el servidor, Entity Framework Core cree automáticamente las **14 tablas** en SQL Server y siembre las cuentas iniciales (`admin`, `mecanico`, `cliente`).

---

## Paso 5 — Publicar el proyecto en MonsterASP.NET

Solo necesitas publicar **`AutoTallerLite.Web`** (él ya incluye la API y Swagger dentro). Elige la opción que te resulte más cómoda:

### Opción 5A — Publicar directo desde Visual Studio (Más fácil)

1. En el panel de MonsterASP.NET, entra a tu sitio web → busca la sección **Web Deploy** y haz clic en **Download Publish Profile** (descargará un archivo `.PublishSettings`).
2. Abre `AutoTallerLite.slnx` en **Visual Studio**.
3. En el Explorador de soluciones, haz clic derecho sobre **`AutoTallerLite.Web`** → **Publicar... (Publish)**.
4. Elige **Importar perfil (Import Profile)** y selecciona el archivo `.PublishSettings` que descargaste.
5. Verifica que la configuración diga **Release** y haz clic en **Publicar (Publish)**.
6. Visual Studio compilará y subirá todos los archivos automáticamente (incluido tu `appsettings.Production.json`).

### Opción 5B — Publicar por comando y subir en ZIP (Sin Visual Studio)

1. Abre PowerShell en la raíz del repositorio y ejecuta:
   ```powershell
   dotnet publish AutoTallerLite.Web/AutoTallerLite.Web.csproj -c Release -o .\publish-monsterasp
   ```
2. Confirma que `appsettings.Production.json` esté dentro de la carpeta `.\publish-monsterasp` (si no se copió, cópialo manualmente ahí).
3. Comprime **el contenido interno** de `.\publish-monsterasp` en un archivo `autotaller.zip` (asegúrate de que `web.config` y `AutoTallerLite.Web.dll` queden en la raíz del ZIP, no dentro de una subcarpeta extra).
4. En el panel de MonsterASP.NET, abre **File Manager** → entra a `wwwroot` → borra el archivo de bienvenida por defecto si existe → sube `autotaller.zip` → haz clic en **Extract / Unpack** → borra `autotaller.zip`.
5. En el panel del sitio, haz clic en **Restart Website**.

---

## Paso 6 — Verificar que todo funcione en vivo

Abre tu navegador y prueba en este orden (reemplaza `tusitio.runasp.net` por tu URL real):

1. **Verificar salud y conexión a SQL Server:**
   - Visita `http://tusitio.runasp.net/api/health`
   - Debes ver un JSON con `"estado": "OK"` y `"baseDatosConectada": true`.
   - *(La primera carga puede tardar 10–20 segundos porque crea las 14 tablas en SQL Server).*

2. **Verificar tu API REST y Swagger:**
   - Visita `http://tusitio.runasp.net/swagger`
   - Verás todos tus endpoints REST (`/api/auth/login`, `/api/clientes`, `/api/ordenes`, `/api/evidencias`, `/api/portal/mecanico`, `/api/portal/cliente`, `/api/usuarios`, etc.).

3. **Probar los 3 portales de la aplicación web:**
   - Visita `http://tusitio.runasp.net`
   - Inicia sesión con las cuentas iniciales:

| Usuario | Contraseña inicial | Rol / Portal |
| --- | --- | --- |
| `admin` | `AutoTaller2026!` | Administrador + Panel de Roles + Facturación CAI |
| `mecanico` | `Mecanico2026!` | Portal del mecánico + subida de evidencias |
| `cliente` | `Cliente2026!` | Portal del cliente + timeline visual + evidencias |

> **Recomendación de seguridad:** Una vez compruebes que todo funciona, entra a **Cambiar contraseña** (o **Usuarios y roles**) y cambia las contraseñas por defecto antes de compartir el enlace públicamente.

---

## Paso 7 — Activar HTTPS gratuito (Let's Encrypt)

1. Con tu sitio ya funcionando en `http://tusitio.runasp.net`, entra al panel de MonsterASP.NET → **SSL / Let's Encrypt** (o abre un ticket de soporte gratuito indicando que ya subiste tu aplicación y deseas activar Let's Encrypt).
2. Cuando te confirmen que SSL está activo, prueba abrir `https://tusitio.runasp.net`.
3. En **File Manager** de MonsterASP.NET, abre `wwwroot/appsettings.Production.json` y cambia:
   ```json
   "ForzarHttps": true
   ```
4. Reinicia el sitio desde el panel (**Restart Website**).

---

## ¿Qué pasa con File Browser en MonsterASP.NET?

- MonsterASP.NET Free es hosting IIS y **no soporta contenedores Docker**, por eso en `appsettings.Production.json` queda configurado `"Proveedor": "Local"`.
- Las fotos y PDFs que suban mecánicos y administradores se guardan automáticamente en `wwwroot/Storage/filebrowser/evidencias/ordenes/orden-00001/...` (dentro de tus **5 GB** gratis) y se visualizan sin problema en todos los portales.
- Si deseas explorar esos archivos como administrador del servidor, puedes abrir la carpeta `Storage/filebrowser/evidencias` directamente desde el **File Manager** del panel de MonsterASP.NET.
- Si más adelante montas **File Browser** en un servidor con Docker (ej. VPS gratuito), solo cambias `"Proveedor": "FileBrowser"` y `"BaseUrl"` en `appsettings.Production.json`.

---

## Solución rápida de problemas comunes

| Problema | Causa probable y solución |
| --- | --- |
| **HTTP Error 500.30** al abrir el sitio | Error al arrancar la app (casi siempre `ConnectionStrings:DefaultConnection` incorrecta o JSON mal cerrado). En el panel de MonsterASP.NET activa logs `stdout` en `web.config` (`stdoutLogEnabled="true"`) y revisa la carpeta `logs/`. |
| **Inicia sesión y regresa al login sin error** | Ocurre si dejaste `"ForzarHttps": true` antes de tener SSL activo. Déjalo en `false` hasta completar el Paso 7. |
| **La primera carga tarda varios segundos** | Es normal en el Plan Free de MonsterASP.NET: el App Pool se pausa tras minutos de inactividad y despierta al recibir una visita. |
| **Al probar `dotnet ef` desde tu PC contra la BD remota** | Usa `--connection` con el string de MonsterASP.NET y asegúrate de incluir `TrustServerCertificate=True;`. |

