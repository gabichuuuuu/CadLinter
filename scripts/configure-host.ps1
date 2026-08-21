# =============================================================================
# configure-host.ps1
# =============================================================================
# Compila SE_CadLinter en la máquina host.
#
# Requisitos:
#   • Windows con .NET SDK 6+ instalado.
#   • PowerShell 5.1 o superior.
#
# Qué hace:
#   1. (Opcional/informativo) detecta la instalación de Solid Edge desde el
#      Registro de Windows, sólo para mostrarla en pantalla.
#   2. Compila la solución completa en modo Release.
#
# Nota: el add-in ya no depende de tener Solid Edge instalado para compilar.
# Referencia el paquete NuGet "Interop.SolidEdge", que incrusta los tipos COM
# necesarios (SolidEdgeFramework) sin distribuir binarios de Siemens.
#
# Uso:
#   .\scripts\configure-host.ps1
# =============================================================================

[CmdletBinding()]
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

function Find-SolidEdgePath {
    $roots = @(
        "HKLM:\SOFTWARE\Siemens\Solid Edge",
        "HKLM:\SOFTWARE\WOW6432Node\Siemens\Solid Edge"
    )

    foreach ($root in $roots) {
        if (Test-Path $root) {
            $versions = Get-ChildItem -Path $root -ErrorAction SilentlyContinue |
                Where-Object { $_.PSChildName -like "Version *" } |
                Sort-Object PSChildName -Descending

            foreach ($versionKey in $versions) {
                $installPath = (Get-ItemProperty -Path $versionKey.PSPath -Name "InstallPath" -ErrorAction SilentlyContinue).InstallPath
                if ($installPath -and (Test-Path $installPath)) {
                    return $installPath
                }
            }
        }
    }

    return $null
}

# -----------------------------------------------------------------------------
# 1. Detección informativa de Solid Edge (no bloquea la compilación)
# -----------------------------------------------------------------------------
$solidEdgePath = Find-SolidEdgePath
if ($solidEdgePath) {
    Write-Host "Solid Edge detectado: $solidEdgePath" -ForegroundColor Green
}
else {
    Write-Host "Solid Edge no detectado en este equipo (no es necesario para compilar)." -ForegroundColor Yellow
}

# -----------------------------------------------------------------------------
# 2. Compilar
# -----------------------------------------------------------------------------
$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionDir = Resolve-Path (Join-Path $scriptDir "..")

Write-Host "Compilando solución en modo $Configuration..." -ForegroundColor Cyan

& dotnet build (Join-Path $solutionDir "SE_CadLinter.sln") -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "La compilación de la solución falló."
}

Write-Host "`nCompilación completada exitosamente." -ForegroundColor Green
Write-Host "Ejecuta '.\scripts\build-release.ps1' para generar el paquete de instalación." -ForegroundColor Yellow
