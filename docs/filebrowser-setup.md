# Integración con File Browser (Gestor Documental Open Source)

**AutoTaller Lite** está preparado con un **gestor documental híbrido** (`IGestorDocumentalService` en `AutoTallerLite.Api/Services/GestorDocumentalHibridoService.cs`) totalmente compatible con **[File Browser](https://filebrowser.org/)**.

---

## Cómo funciona la arquitectura híbrida

Todas las evidencias subidas desde:
- **Portal del Mecánico** (`PortalMecanico/Orden`)
- **Detalle de Orden (Administrador)** (`OrdenesTrabajo/Detalles`)
- **Inspecciones** (`Inspecciones/Detalles`)

se almacenan y organizan automáticamente con una estructura limpia por número de orden:

```text
/evidencias/
  └── ordenes/
      ├── orden-00001/
      │   ├── inspeccion-1/
      │   │   └── 20261208-231500-a1b2c3d4.jpg
      │   └── proceso/
      │       └── 20261208-234012-e5f6g7h8.pdf
      └── orden-00002/
          └── proceso/
```

En SQL Server (`EvidenciasInspeccion`) únicamente se guardan los metadatos (`RutaArchivo`, `NombreOriginal`, `Etapa`, `TipoContenido`, `ProveedorAlmacenamiento`, `SubidoPorUsuarioId`), nunca los archivos binarios.

Las descargas y vistas previas para **Administrador**, **Mecánico** y **Cliente** pasan por el proxy autenticado `/Evidencias/Archivo/{id}` → `GET /api/evidencias/{id}/archivo`, validando permisos por rol sin exponer nunca las credenciales de File Browser al navegador.

---

## Modos soportados en `AutoTallerLite.Api/appsettings.json`

```json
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
```

| Proveedor | Comportamiento |
| --- | --- |
| `Local` *(por defecto)* | Guarda los archivos en `AutoTallerLite.Api/Storage/filebrowser/evidencias/...`. Funciona sin levantar servicios adicionales y, al iniciar File Browser montando esa carpeta, todas las evidencias aparecen de inmediato. |
| `FileBrowser` | Se autentica contra `POST /api/login` de File Browser, crea las carpetas por orden (`POST /api/resources/.../`), sube archivos vía `POST /api/resources/...?override=true`, sirve vistas previas con `GET /api/raw/...` y elimina con `DELETE /api/resources/...`. Si `FallbackALocalSiNoDisponible` está en `true`, cae automáticamente a disco local si File Browser estuviera apagado. |

---

## Opción 1 — Levantar File Browser con Docker Compose (Recomendado)

Desde la raíz del repositorio:

```powershell
docker compose -f docker-compose.filebrowser.yml up -d
```

- **URL de File Browser:** `http://localhost:8085`
- **Usuario inicial:** `admin`
- **Contraseña inicial:** `AutoTallerFB2026!`

> Puedes verificar la conexión en vivo desde el panel administrativo en **Seguridad y documentos → Gestor File Browser** (`/Usuarios/GestorDocumental`).

---

## Opción 2 — Ejecutar File Browser nativo en Windows (sin Docker)

1. Descarga `windows-amd64-filebrowser.zip` desde [GitHub Releases de File Browser](https://github.com/filebrowser/filebrowser/releases).
2. Ejecuta desde la raíz del proyecto:

```powershell
.\filebrowser.exe -r ".\AutoTallerLite.Api\Storage\filebrowser" -p 8085 -a 127.0.0.1
```

3. Inicia sesión en `http://localhost:8085` (File Browser imprime la contraseña inicial en consola la primera vez, o puedes configurarla con `filebrowser users update admin --password AutoTallerFB2026!`).
4. Si deseas que la API cargue archivos directamente vía REST contra File Browser, cambia `"Proveedor": "FileBrowser"` en `AutoTallerLite.Api/appsettings.json`.

---

## Cuentas demo iniciales de la aplicación

Al iniciar `AutoTallerLite.Api` tras aplicar las migraciones (`dotnet ef database update`), quedan listas tres cuentas para probar cada portal:

| Usuario | Contraseña | Rol | Portal |
| --- | --- | --- | --- |
| `admin` | `AutoTaller2026!` | `Administrador` | Panel administrativo + Roles + Gestor File Browser |
| `mecanico` | `Mecanico2026!` | `Mecanico` | Portal del mecánico (órdenes asignadas y subida de evidencias) |
| `cliente` | `Cliente2026!` | `Cliente` | Portal del cliente (timeline, estado, evidencias y facturas) |

