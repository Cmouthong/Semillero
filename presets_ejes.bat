@echo off
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\presets_ejes.ps1"
set CODIGO=%ERRORLEVEL%
echo.
if not "%CODIGO%"=="0" echo El gestor termino con codigo %CODIGO%.
pause
exit /b %CODIGO%
