@echo off
rem Levanta la API publicada (Aplicación/) sobre la base FarmeORT, sin tocar los datos.
rem Variables opcionales: DB (por defecto FarmeORT), SERVER (por defecto .\SQLEXPRESS), PORT (por defecto 5193).
chcp 65001 >nul
if not defined DB set DB=FarmeORT
if not defined SERVER set SERVER=.\SQLEXPRESS
if not defined PORT set PORT=5193
rem Se ejecuta desde dentro de Aplicación para que la API lea su appsettings.json (CORS de la SPA).
cd /d "%~dp0..\Aplicación" || (pause & exit /b 1)
set "ConnectionStrings__FarmeORT=Server=%SERVER%;Database=%DB%;Trusted_Connection=True;TrustServerCertificate=True"
echo API en http://localhost:%PORT%/api/v1 sobre la base %DB%. Cerrar esta ventana para frenarla.
dotnet FarmeORT.WebApi.dll --urls http://localhost:%PORT%
pause
