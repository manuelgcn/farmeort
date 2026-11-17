@echo off
rem Clic derecho -> Ejecutar como administrador. Instala la API y la SPA en el IIS de esta maquina (ver Datos/README.md).
rem Opciones: instalar-iis.cmd -Ip 10.0.0.15   /   instalar-iis.cmd -BaseVacia
net session >nul 2>&1 || (echo Ejecutar como administrador: clic derecho en instalar-iis.cmd. & pause & exit /b 1)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar-iis.ps1" %*
pause
