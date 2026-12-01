# Taller-Web-Lite

## Base de datos y acceso

Configura `ConnectionStrings:DefaultConnection` para tu base de desarrollo de SQL Server
y aplica las migraciones de Entity Framework. En Visual Studio puedes usar
`Update-Database` desde la consola del Administrador de paquetes.

El administrador inicial se crea mediante la migración `SeedAdministrador`, por lo
que todos los integrantes trabajan con las mismas credenciales:

| Usuario | Contraseña |
| --- | --- |
| `admin` | `AutoTaller2026!` |

Después de hacer pull de los cambios, actualiza tu base de datos:

```powershell
dotnet ef database update
```

La migración crea el usuario `admin` si no existe. Si ya existía con otra
contraseña, la restablece a la indicada arriba. Se aplica una sola vez por base
de datos.

> Estas credenciales son únicamente para el entorno académico/local. En un
> despliegue real deben cambiarse.

## Ejecutar la aplicación

Usa el perfil **https** de Visual Studio o ejecuta:

```powershell
dotnet run --launch-profile https
```

Abre `https://localhost:7201` e inicia sesión para acceder a Clientes, Vehículos,
Mecánicos, Inspecciones y Observaciones.

## Crear un administrador manualmente (opcional)

Solo si la tabla `Usuarios` está vacía y no se aplicó la migración del seed, puedes
crear un administrador desde PowerShell en la carpeta del proyecto. Usa un nombre
de hasta 50 caracteres y una contraseña de 12 a 256 caracteres.

```powershell
$credencial = Get-Credential -Message 'Credenciales del administrador de AutoTaller Lite'
$env:AdminSetup__Username = $credencial.UserName
$env:AdminSetup__Password = $credencial.GetNetworkCredential().Password
try {
    dotnet run --launch-profile https -- --crear-admin
} finally {
    Remove-Item Env:AdminSetup__Username, Env:AdminSetup__Password
    Remove-Variable credencial
}
```

La cuenta se crea con el rol `Administrador`, requerido para acceder a los
módulos de gestión.
