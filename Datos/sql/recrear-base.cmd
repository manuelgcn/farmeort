@echo off
rem Borra la base y la vuelve a crear con el script SQL recibido. Lo usan cargar-con-datos.cmd y cargar-vacia.cmd.
rem Variables opcionales: DB (por defecto FarmeORT), SERVER (por defecto .\SQLEXPRESS), SIN_CONFIRMAR=1 para no preguntar.
chcp 65001 >nul
if not defined DB set DB=FarmeORT
if not defined SERVER set SERVER=.\SQLEXPRESS

echo Esto BORRA la base %DB% de %SERVER% y la vuelve a crear con %~1.
echo Cerrar antes la API si esta corriendo.
if not defined SIN_CONFIRMAR choice /c SN /m "Continuar"
if errorlevel 2 exit /b 1

sqlcmd -S %SERVER% -E -C -b -Q "IF DB_ID('%DB%') IS NOT NULL BEGIN ALTER DATABASE [%DB%] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [%DB%]; END" || goto error
sqlcmd -S %SERVER% -E -C -b -f 65001 -v DatabaseName=%DB% -i "%~dp0%~1" >nul || goto error
echo Listo: base %DB% creada con %~1.
exit /b 0

:error
echo.
echo Fallo. Revisar que SQL Server este corriendo en %SERVER%.
exit /b 1
