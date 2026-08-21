# =============================================================================
# install.ps1
# =============================================================================
# Instala (registra) el add-in SE_CadLinter en la máquina host.
#
# Requisitos:
#   • Ejecutar como administrador.
#   • .NET Framework 4.8 instalado (regasm.exe disponible).
#   • Solid Edge instalado.
#   • Haber compilado previamente con configure-host.ps1.
#
# Qué hace:
#   1. Registra el ensamblado COM con regasm.exe.
#   2. Añade las claves del Registro para que Solid Edge descubra el add-in.
#   3. Muestra éxito o error.
#
# Uso:
#   .\scripts\install.ps1
# =============================================================================

[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionDir = Resolve-Path (Join-Path $scriptDir "..")

# Detectar modo distribuido: la DLL está al lado del script (out/Release/)
$distributedDll = Join-Path $scriptDir "SE_CadLinter.AddIn.dll"
if (Test-Path $distributedDll) {
    $dllPath = $distributedDll
}
else {
    # Modo desarrollo: la DLL está en el árbol de solución
    $binDir  = Join-Path $solutionDir "src\SE_CadLinter.AddIn\bin\$Configuration\net48"
    $dllPath = Join-Path $binDir "SE_CadLinter.AddIn.dll"
}

$clsid       = "{A1B2C3D4-E5F6-7890-ABCD-EF123456789A}"
$progId      = "SE_CadLinter.AddIn"
$addInName   = "SE_CadLinter"

# -----------------------------------------------------------------------------
# Helpers
# -----------------------------------------------------------------------------
function Test-Administrator {
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object System.Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Find-RegAsm {
    $fwDir = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $regasm = Join-Path $fwDir "regasm.exe"
    if (Test-Path $regasm) { return $regasm }

    $fwDir = "$env:windir\Microsoft.NET\Framework\v4.0.30319"
    $regasm = Join-Path $fwDir "regasm.exe"
    if (Test-Path $regasm) { return $regasm }

    throw "No se encontró regasm.exe. Asegúrate de tener .NET Framework 4.8 instalado."
}

function Find-SolidEdgeVersionKey {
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
                return $versionKey.PSPath
            }
        }
    }

    return $null
}

# -----------------------------------------------------------------------------
# Validaciones
# -----------------------------------------------------------------------------
if (-not (Test-Administrator)) {
    throw "Este script debe ejecutarse como administrador. Cierra PowerShell y vuelve a abrirlo con 'Ejecutar como administrador'."
}

if (-not $Uninstall -and -not (Test-Path $dllPath)) {
    throw "No se encontró '$dllPath'. Compila primero con .\scripts\configure-host.ps1"
}

# -----------------------------------------------------------------------------
# Desinstalación
# -----------------------------------------------------------------------------
if ($Uninstall) {
    Write-Host "Desinstalando SE_CadLinter.AddIn..." -ForegroundColor Yellow

    $regasm = Find-RegAsm
    if (Test-Path $dllPath) {
        & $regasm /unregister "$dllPath" | Out-Null
    }

    $versionKey = Find-SolidEdgeVersionKey
    if ($versionKey) {
        $addInsKey = "$versionKey\AddIns"
        if (Test-Path "$addInsKey\$clsid") {
            Remove-Item -Path "$addInsKey\$clsid" -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    $hkcrClsid = "Registry::HKEY_CLASSES_ROOT\CLSID\$clsid"
    if (Test-Path $hkcrClsid) {
        Remove-Item -Path $hkcrClsid -Recurse -Force -ErrorAction SilentlyContinue
    }

    $hkcrProgId = "Registry::HKEY_CLASSES_ROOT\$progId"
    if (Test-Path $hkcrProgId) {
        Remove-Item -Path $hkcrProgId -Recurse -Force -ErrorAction SilentlyContinue
    }

    Write-Host "SE_CadLinter.AddIn desinstalado correctamente." -ForegroundColor Green
    return
}

# -----------------------------------------------------------------------------
# Instalación
# -----------------------------------------------------------------------------
Write-Host "Instalando SE_CadLinter.AddIn..." -ForegroundColor Cyan
Write-Host "Ensamblado: $dllPath" -ForegroundColor Gray

$regasm = Find-RegAsm
& $regasm /codebase "$dllPath"
if ($LASTEXITCODE -ne 0) {
    throw "regasm.exe falló al registrar el ensamblado."
}

$versionKey = Find-SolidEdgeVersionKey
if (-not $versionKey) {
    Write-Warning "No se encontró la clave de versión de Solid Edge. El add-in está registrado COM pero Solid Edge puede no cargarlo automáticamente."
}
else {
    $addInsKey = "$versionKey\AddIns"
    if (-not (Test-Path $addInsKey)) {
        New-Item -Path $addInsKey -Force | Out-Null
    }

    $addInKey = "$addInsKey\$clsid"
    New-Item -Path $addInKey -Force | Out-Null
    New-ItemProperty -Path $addInKey -Name "Name"          -Value $addInName -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $addInKey -Name "Description"   -Value "CAD Linter add-in for Solid Edge" -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $addInKey -Name "LoadBehavior"  -Value 1 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $addInKey -Name "Progid"        -Value $progId -PropertyType String -Force | Out-Null

    Write-Host "Add-in registrado en Solid Edge ($versionKey)." -ForegroundColor Green
}

Write-Host "`nInstalación completada. Reinicia Solid Edge para cargar el add-in." -ForegroundColor Green
