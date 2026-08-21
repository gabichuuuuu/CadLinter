@echo off
REM =============================================================================
REM install.bat
REM =============================================================================
REM Instalador de doble-click para SE_CadLinter.AddIn.
REM
REM Requisitos:
REM   • Ejecutar como administrador (el propio batch solicita elevación).
REM   • Haber compilado previamente con .\scripts\configure-host.ps1
REM
REM Qué hace:
REM   1. Solicita privilegios de administrador si no los tiene.
REM   2. Ejecuta install.ps1 para registrar el add-in.
REM =============================================================================

net session >nul 2>&1
if %errorLevel% neq 0 (
    echo Solicitando privilegios de administrador...
    PowerShell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

set SCRIPTDIR=%~dp0
PowerShell -ExecutionPolicy Bypass -File "%SCRIPTDIR%install.ps1" -Configuration Release

if %errorLevel% neq 0 (
    echo.
    echo ERROR: La instalacion fallo.
    pause
    exit /b %errorLevel%
)

echo.
echo Instalacion completada.
pause
