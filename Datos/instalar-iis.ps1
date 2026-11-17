# Instala FarmeORT en el IIS de esta máquina (máquina 1 de la defensa): pasos 1 a 7 de Datos/README.md.
# Se ejecuta como administrador, con instalar-iis.cmd. Se puede repetir: borra y vuelve a crear los sitios y la base.
param(
    [string]$Ip,
    [switch]$BaseVacia,
    [string]$Servidor = '.\SQLEXPRESS'
)
$ErrorActionPreference = 'Stop'
$reloj = [Diagnostics.Stopwatch]::StartNew()
function Paso($texto) { Write-Host ("[{0:mm\:ss}] {1}" -f $reloj.Elapsed, $texto) -ForegroundColor Cyan }
function Fallar($texto) { Write-Host "ERROR: $texto" -ForegroundColor Red; exit 1 }

$repo = Split-Path $PSScriptRoot -Parent
$aplicacion = Get-ChildItem $repo -Directory | Where-Object Name -like 'Aplicaci*n' | Select-Object -First 1
$destino = 'C:\inetpub\wwwroot\FarmeORT'
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
$api = 'FarmeORT-API'
$spa = 'FarmeORT-SPA'

Paso '0. Verificar la máquina'
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Fallar 'ejecutar como administrador (clic derecho en instalar-iis.cmd).' }
if (-not (Test-Path $appcmd)) { Fallar 'IIS no está instalado.' }
if (-not (Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll")) { Fallar 'falta el ASP.NET Core 10 Hosting Bundle (instalarlo después de IIS y ejecutar iisreset).' }
if (-not (Test-Path "$env:ProgramFiles\dotnet\shared\Microsoft.AspNetCore.App\10.*")) { Fallar 'falta el runtime de ASP.NET Core 10: instalar el Hosting Bundle 10 (con uno más viejo la API da 500.31).' }
if (-not (Test-Path "$env:windir\System32\inetsrv\rewrite.dll")) { Fallar 'falta URL Rewrite: https://www.microsoft.com/en-us/download/details.aspx?id=47337' }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { Fallar 'falta sqlcmd.' }
if (-not $aplicacion) { Fallar "no se encontró la carpeta Aplicación en $repo." }

if (-not $Ip) {
    $Ip = @((Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway } | Select-Object -First 1).IPv4Address.IPAddress)[0]
}
if (-not $Ip) { Fallar 'no se pudo detectar la IP; pasarla con -Ip 10.0.0.15.' }
Write-Host "    IP de esta máquina: $Ip"

Paso '1. Copiar los archivos'
foreach ($sitio in $api, $spa) {
    if (& $appcmd list site $sitio) { & $appcmd delete site $sitio | Out-Null }
    if (& $appcmd list apppool $sitio) { & $appcmd delete apppool $sitio | Out-Null }
}
# IIS tarda unos segundos en soltar la dll de la API después de borrar el pool.
for ($i = 1; Test-Path $destino; $i++) {
    try { Remove-Item -Recurse -Force $destino } catch { if ($i -ge 10) { Fallar "no se pudo borrar $destino`: $_" }; Start-Sleep -Seconds 1 }
}
Copy-Item -Recurse $aplicacion.FullName $destino
Copy-Item -Recurse -Force "$PSScriptRoot\importacion" 'C:\inetpub\wwwroot'

Paso '2. Base de datos'
$script = if ($BaseVacia) { 'FarmeORT-vacia.sql' } else { 'FarmeORT-datos.sql' }
sqlcmd -S $Servidor -E -C -b -Q "IF DB_ID('FarmeORT') IS NOT NULL BEGIN ALTER DATABASE [FarmeORT] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [FarmeORT]; END"
if ($LASTEXITCODE) { Fallar "no se pudo conectar a SQL Server en $Servidor." }
sqlcmd -S $Servidor -E -C -b -f 65001 -v DatabaseName=FarmeORT -i "$PSScriptRoot\sql\$script" | Out-Null
if ($LASTEXITCODE) { Fallar "falló $script." }

Paso '4. Sitio de la API (puerto 5193) y acceso a la base'
# Un IIS recién instalado bloquea estas secciones y el web.config de la API da 500.19 (0x80070021).
& $appcmd unlock config -section:system.webServer/modules | Out-Null
& $appcmd unlock config -section:system.webServer/handlers | Out-Null
& $appcmd add apppool /name:$api /managedRuntimeVersion:"" | Out-Null
& $appcmd add site /name:$api /physicalPath:$destino /bindings:"http/*:5193:" | Out-Null
& $appcmd set app "$api/" /applicationPool:$api | Out-Null
$login = "IIS APPPOOL\$api"
sqlcmd -S $Servidor -E -C -b -Q "IF SUSER_ID(N'$login') IS NULL CREATE LOGIN [$login] FROM WINDOWS; ALTER SERVER ROLE sysadmin ADD MEMBER [$login];"
if ($LASTEXITCODE) { Fallar "no se pudo dar acceso a $login en SQL Server." }

Paso '5. CORS: agregar el origen de la SPA (y la instancia de SQL Server en la connection string)'
$config = "$destino\appsettings.json"
$origenes = '"AllowedOrigins": [ "http://localhost:4200", "http://localhost:8080", "http://' + $Ip + ':8080" ]'
$servidorJson = $Servidor.Replace('\', '\\')   # dentro del JSON la barra va doble
$texto = [IO.File]::ReadAllText($config) -replace '"AllowedOrigins":\s*\[[^\]]*\]', $origenes
$texto = [regex]::Replace($texto, 'Server=[^;"]*', { "Server=$servidorJson" })
[IO.File]::WriteAllText($config, $texto)

Paso '6. Sitio de la SPA (puerto 8080)'
& $appcmd add apppool /name:$spa /managedRuntimeVersion:"" | Out-Null
& $appcmd add site /name:$spa /physicalPath:"$destino\spa" /bindings:"http/*:8080:" | Out-Null
& $appcmd set app "$spa/" /applicationPool:$spa | Out-Null

Paso '7. IP de la API en la SPA'
$cambiados = Get-ChildItem "$destino\spa\*.js" | Where-Object { Select-String -LiteralPath $_.FullName -Pattern 'localhost:5193' -SimpleMatch -Quiet }
if (-not $cambiados) { Fallar 'no se encontró localhost:5193 en ningún .js de la SPA.' }
foreach ($js in $cambiados) {
    [IO.File]::WriteAllText($js.FullName, ([IO.File]::ReadAllText($js.FullName) -replace 'localhost:5193', "${Ip}:5193"))
    Write-Host "    cambió $($js.Name)"
}

Paso 'Firewall: abrir 5193 y 8080 para la máquina 2'
netsh advfirewall firewall delete rule name="FarmeORT" | Out-Null
netsh advfirewall firewall add rule name="FarmeORT" dir=in action=allow protocol=TCP localport=5193,8080 | Out-Null

Paso 'Prueba'
try {
    $torneos = Invoke-RestMethod "http://${Ip}:5193/api/v1/tournaments" -TimeoutSec 60
    Write-Host "    API: OK ($(@($torneos).Count) torneos)" -ForegroundColor Green
} catch { Fallar "la API no responde: $($_.Exception.Message). Ver la tabla 'Si algo falla' de Datos/README.md." }
try {
    $null = Invoke-WebRequest "http://${Ip}:8080/tournaments" -UseBasicParsing -TimeoutSec 30
    Write-Host '    SPA: OK' -ForegroundColor Green
} catch { Fallar "la SPA no responde: $($_.Exception.Message)." }

Paso 'Listo'
Write-Host ''
Write-Host "  En la máquina 2 (con el proxy desactivado) abrir:  http://${Ip}:8080" -ForegroundColor Green
Write-Host "  API:                                               http://${Ip}:5193/api/v1/tournaments"
