# CadLinter

Add-in para **Solid Edge** que audita documentos (piezas, ensamblajes,
chapa, planos) contra un conjunto de reglas configurables y reporta
hallazgos de calidad/normativa de diseño.

> Proyecto **sólo para Windows**: Solid Edge no funciona en otros sistemas
> operativos, y el add-in se registra vía COM en el Registro de Windows.

## Descargar e instalar (usuarios finales)

1. Ve a la pestaña **[Releases](../../releases)** de este repositorio y
   descarga el `CadLinter-Release.zip` más reciente.
2. Extrae el ZIP en cualquier carpeta (ej. `C:\CadLinter`).
3. Clic derecho sobre `install.bat` → **Ejecutar como administrador**.
4. Abre Solid Edge → pestaña **CadLinter** → botón **Run CadLinter**.

Guía detallada para principiantes: [`docs/INSTALL.md`](docs/INSTALL.md) ·
Resumen rápido: [`docs/INSTALL-RAPIDO.txt`](docs/INSTALL-RAPIDO.txt).

## Compilar desde código

Requiere Windows + [.NET SDK](https://dotnet.microsoft.com/download) 6 u
superior. **No** hace falta tener Solid Edge instalado: el add-in referencia
el paquete NuGet `Interop.SolidEdge`, que incrusta los tipos COM necesarios.

```powershell
.\scripts\configure-host.ps1   # compila la solución
.\scripts\build-release.ps1    # genera out\CadLinter-Release.zip
```

## Arquitectura

| Proyecto | Depende de COM Solid Edge | Responsabilidad |
|---|---|---|
| `src/CadLinter.Core` | No | Motor de auditoría, modelos, configuración. |
| `src/CadLinter.Rules` | No | Implementaciones de `IRule`. |
| `src/CadLinter.AddIn` | Sí | Add-in que conecta el motor con Solid Edge. |
| `tests/CadLinter.Core.Tests` | No | Tests unitarios del motor (sin COM). |

Detalles de diseño, convenciones y cómo añadir una regla nueva:
[`AGENTS.md`](AGENTS.md).

## Desarrollo

```bash
dotnet build CadLinter.sln
dotnet test tests/CadLinter.Core.Tests/CadLinter.Core.Tests.csproj
```

## Licencia

[MIT](LICENSE).
