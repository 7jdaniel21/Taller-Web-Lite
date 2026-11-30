# Taller-Web-Lite

## Acceso al Sprint 2

Configura `ConnectionStrings:DefaultConnection` para tu base de desarrollo de SQL Server
y aplica las migraciones de Entity Framework. En Visual Studio puedes usar
`Update-Database` desde la consola del Administrador de paquetes.

Si la tabla Usuarios está vacía, crea el administrador desde PowerShell en la
carpeta del proyecto. Usa un nombre de hasta 50 caracteres y una contraseña de
12 a 256 caracteres.

La cuenta se crea con el rol `Administrador`, requerido para acceder a los
módulos de gestión. La migración que agrega el rol conserva el acceso de las
cuentas existentes.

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

Usa el perfil **https** de Visual Studio o ejecuta
`dotnet run --launch-profile https` y abre `https://localhost:7201`.
Inicia sesión para acceder a Clientes, Vehículos y Mecánicos.
