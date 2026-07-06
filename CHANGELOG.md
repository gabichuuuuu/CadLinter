# Changelog

Todas las versiones notables de este proyecto se documentan en este archivo.
El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).

## [Unreleased]

### Fixed
- `CadLinter.sln` no compilaba nunca el proyecto `CadLinter.AddIn`: faltaban
  las líneas `.Build.0` en `ProjectConfigurationPlatforms` para su GUID
  (Debug y Release). Sin ellas, `dotnet build CadLinter.sln` lo omitía en
  silencio, lo que hacía fallar el empaquetado en CI (`build-release.ps1`
  no encontraba `src\CadLinter.AddIn\bin\Release\net48`).
- **`CadLinter.AddIn` nunca había compilado hasta ahora** (la carpeta
  `lib/SolidEdge/` estaba vacía), lo que ocultaba que `AddIn.cs` implementaba
  nombres de método/tipo inexistentes en la API real de Solid Edge:
  `OnConnectToSolidEdge` → `OnConnection`, `OnDisconnectFromSolidEdge` →
  `OnDisconnection`, `SEConnectModes`/`SEDisconnectModes`/`AddInGuiTypes`
  (no existen) → `SeConnectMode`/`SeDisconnectMode`, y la firma de
  `OnConnectToEnvironment` corregida a `(string, object, bool)`. Verificado
  contra la documentación oficial de Siemens de `ISolidEdgeAddIn`.
- Colisión de nombres en `AddInBootstrap.cs`: la propiedad de instancia
  `LoggerFactory` ocultaba la clase estática `Microsoft.Extensions.Logging.LoggerFactory`,
  provocando errores de compilación al invocar `LoggerFactory.Create(...)`.
- Faltaba la referencia a `Microsoft.CSharp` (necesaria para `dynamic`) y al
  paquete `Microsoft.Extensions.Logging.Debug` (necesario para `AddDebug()`).

### Changed
- El add-in ya no requiere copiar manualmente `Interop.SolidEdge.dll` /
  `Interop.SEInstallData.dll` desde una instalación de Solid Edge. Ahora usa
  el paquete NuGet `Interop.SolidEdge` (v220.2.0, tipos incrustados), lo que
  permite compilar en cualquier equipo Windows sin Solid Edge instalado.
- Proyecto reorganizado como Windows-only: se elimina el flujo de compilación
  desde Linux (`build-release.sh`).
- Documentación de instalación movida a `docs/`.

### Added
- Workflow de GitHub Actions (`.github/workflows/release.yml`) que compila y
  publica `CadLinter-Release.zip` como asset de Release al crear un tag `v*`.
- `LICENSE` (MIT).
- `nuget.config` fijando `nuget.org` como fuente de paquetes.

### Removed
- Carpeta `lib/SolidEdge/` (ya no es necesaria).
- `scripts/build-release.sh`.

## [0.1.0] - Initial

- Motor de auditoría (`CadLinter.Core`), reglas (`CadLinter.Rules`) y add-in
  COM para Solid Edge (`CadLinter.AddIn`) con regla de demostración
  `SE-DEMO-001`.
