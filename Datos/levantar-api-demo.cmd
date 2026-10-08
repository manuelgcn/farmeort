@echo off
chcp 65001 >nul
rem Borra y vuelve a cargar la base FarmeORTVideo (nunca toca FarmeORT) y levanta la API publicada en http://localhost:5193.
cd /d "%~dp0.."
if not defined DB set DB=FarmeORTVideo
if not defined PORT set PORT=5193

echo Borrando la base %DB% (si existe)...
sqlcmd -S .\SQLEXPRESS -E -C -b -Q "IF DB_ID('%DB%') IS NOT NULL BEGIN ALTER DATABASE [%DB%] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [%DB%]; END" || goto error

echo Cargando la base %DB% con los datos de prueba...
sqlcmd -S .\SQLEXPRESS -E -C -b -f 65001 -v DatabaseName=%DB% -i Datos\FarmeORT-datos.sql >nul || goto error

echo Levantando la API en http://localhost:%PORT% (Ctrl + C para frenarla)...
set "ConnectionStrings__FarmeORT=Server=.\SQLEXPRESS;Database=%DB%;Trusted_Connection=True;TrustServerCertificate=True"
dotnet "Aplicación\FarmeORT.WebApi.dll" --urls http://localhost:%PORT%
pause
exit /b

:error
echo.
echo Fallo. Revisar que SQL Server Express este corriendo y que la API no este abierta en otra ventana.
pause
exit /b 1
