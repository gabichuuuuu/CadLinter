# =============================================================================
# build-release.ps1
# =============================================================================
# Empaqueta SE_CadLinter para distribuir a otro equipo.
#
# Requisitos:
#   • Haber ejecutado configure-host.ps1 previamente en la máquina host.
#
# Qué hace:
#   1. Compila todo en Release.
#   2. Copia DLLs, config y scripts a out\Release.
#   3. Genera un ZIP listo para copiar al equipo destino.
#
# Uso:
#   .\scripts\build-release.ps1
# =============================================================================

[CmdletBinding()]
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionDir = Resolve-Path (Join-Path $scriptDir "..")
$outDir      = Join-Path $solutionDir "out\$Configuration"
$zipPath     = Join-Path $solutionDir "out\SE_CadLinter-Release.zip"

function Copy-ReleaseArtifacts {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null

    $sourceBin = Join-Path $solutionDir "src\SE_CadLinter.AddIn\bin\$Configuration\net48"

    if (-not (Test-Path $sourceBin)) {
        throw "No se encontró la carpeta de salida del add-in: $sourceBin. Ejecuta primero .\scripts\configure-host.ps1"
    }

    # Copiar todos los ensamblados y archivos de salida del add-in.
    Get-ChildItem -Path $sourceBin -File | ForEach-Object {
        Copy-Item -Path $_.FullName -Destination $outDir -Force
    }

    # Configuración
    Copy-Item -Path (Join-Path $solutionDir "config\rules.config.json") -Destination $outDir -Force

    # Scripts de instalación
    Copy-Item -Path (Join-Path $scriptDir "install.bat") -Destination $outDir -Force
    Copy-Item -Path (Join-Path $scriptDir "install.ps1") -Destination $outDir -Force
}

Write-Host "Empaquetando SE_CadLinter en Release..." -ForegroundColor Cyan

Copy-ReleaseArtifacts

# Generar ZIP
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

Compress-Archive -Path "$outDir\*" -DestinationPath $zipPath -Force

Write-Host "`nPaquete generado:" -ForegroundColor Green
Write-Host "  Carpeta: $outDir" -ForegroundColor Green
Write-Host "  ZIP:     $zipPath" -ForegroundColor Green
Write-Host "`nCopia el contenido de '$outDir' o el ZIP al equipo destino y ejecuta install.bat como administrador." -ForegroundColor Yellow
