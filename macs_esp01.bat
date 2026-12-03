@echo off
setlocal
cd /d "%~dp0"

:menu
cls
echo ============================================================
echo   Identificar modulos ESP-01S - Tesis MoCap
echo ============================================================
echo.
echo   1. Leer MAC y numero asignado desde el flasher FTDI (COM6)
echo      Un solo ESP-01S en modo PROG. No requiere Arduino.
echo.
echo   2. Detectar MACs y numeros desde el receptor (COM3, 1 Mbps)
echo      Todos los nodos encendidos. Cierra Tesis MoCap y Arduino.
echo.
echo   3. Auditar modulos: compara la ultima captura con el flasher
echo      Requiere haber ejecutado la opcion 2. Lee cada ESP-01S uno por uno.
echo.
echo   4. Salir
echo.
set /p opcion=Opcion [1-4]: 

if "%opcion%"=="1" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0macs_esp01.ps1" -Modo Flasher
    echo.
    pause
    goto menu
)

if "%opcion%"=="2" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0macs_esp01.ps1" -Modo Receptor
    echo.
    pause
    goto menu
)

if "%opcion%"=="3" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0macs_esp01.ps1" -Modo Auditoria
    echo.
    pause
    goto menu
)

if "%opcion%"=="4" exit /b

goto menu
