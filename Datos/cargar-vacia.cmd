@echo off
rem Deja la base FarmeORT con el esquema y sin datos, y ofrece levantar la API.
call "%~dp0sql\recrear-base.cmd" FarmeORT-vacia.sql || (pause & exit /b 1)
if defined SIN_CONFIRMAR exit /b 0
choice /c SN /m "Levantar la API ahora"
if errorlevel 2 (pause & exit /b 0)
call "%~dp0levantar-api.cmd"
