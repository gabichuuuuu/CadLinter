# Cómo instalar SE_CadLinter — Guía para principiantes

Esta guía te explica, paso a paso y sin tecnicismos, cómo instalar SE_CadLinter
para que funcione en Solid Edge. SE_CadLinter es un proyecto **sólo para
Windows** (Solid Edge no funciona en otros sistemas operativos).

---

## Opción A — Ya tienes el ZIP (la más rápida)

Si alguien te ha pasado `SE_CadLinter-Release.zip` (por pen, correo, red, o
descargado desde la página de **Releases** del repositorio de GitHub), ve
directamente al [Paso 3](#paso-3--instalar-en-los-ordenadores-de-los-usuarios).

## Opción B — Vas a compilarlo tú desde el código

### Lo que necesitas
- **Windows 10 u 11**.
- Tener instalado el **.NET SDK** (herramienta gratuita de Microsoft). Si no
  lo tienes, descárgalo de [dotnet.microsoft.com](https://dotnet.microsoft.com/download)
  e instálalo como cualquier otro programa.
- **No** necesitas Solid Edge instalado en este ordenador para compilar: el
  proyecto descarga automáticamente (vía NuGet) los tipos necesarios para
  hablar con Solid Edge.

### Para instalar en los ordenadores de los usuarios finales
- **Windows 10 u 11** con Solid Edge 2023 o superior ya instalado.
- **Permisos de Administrador** en ese ordenador.
- Nada más. No necesitan instalar .NET ni nada de programación.

---

## Paso 2 — Crear el paquete de instalación

1. Pulsa la tecla **Windows**, escribe **PowerShell** y haz clic derecho →
   **Ejecutar como administrador**.
2. Navega a la carpeta del proyecto escribiendo:
   ```
   cd "C:\ruta\donde\está\SE_CadLinter"
   ```
   > Consejo: escribe `cd "`, arrastra la carpeta desde el explorador, cierra
   > comillas y pulsa Enter.
3. Ejecuta:
   ```
   .\scripts\configure-host.ps1
   ```
   Esto compila el proyecto (descarga las dependencias necesarias la primera vez).
4. Cuando termine, ejecuta:
   ```
   .\scripts\build-release.ps1
   ```
5. El archivo `.zip` estará en la carpeta `out\SE_CadLinter-Release.zip`.

---

## Paso 3 — Instalar en los ordenadores de los usuarios

Ahora lleva el archivo `SE_CadLinter-Release.zip` al ordenador Windows donde quieras
instalar SE_CadLinter (por USB, correo, red, o descargado directamente desde
GitHub → Releases).

### En cada PC con Solid Edge

1. **Extrae el ZIP**: haz clic derecho sobre `SE_CadLinter-Release.zip` →
   **Extraer todo...** → elige una carpeta (por ejemplo `C:\SE_CadLinter`).
2. Dentro de esa carpeta verás varios archivos. Busca el que se llama **`install.bat`**.
3. Haz **clic derecho** sobre `install.bat` y selecciona **Ejecutar como administrador**.
4. Si Windows te pregunta si estás seguro, di que **Sí**.
5. Aparecerá una ventana negra que trabaja unos segundos. Si al final pone
   "Instalación completada", ya está.

> **¿Qué ha pasado?** El instalador le ha dicho a Windows y a Solid Edge que existe
> un nuevo complemento llamado SE_CadLinter. Solo hay que hacer esto una vez por ordenador.

---

## Paso 4 — Usar SE_CadLinter en Solid Edge

1. Abre **Solid Edge** normalmente.
2. Abre cualquier documento (una pieza 3D, un plano, un ensamblaje...).
3. En la parte superior de la ventana, busca una pestaña nueva llamada **SE_CadLinter**.
   > Si no la ves, reinicia Solid Edge. A veces hay que cerrarlo y volver a abrirlo
   > la primera vez.
4. Dentro de esa pestaña verás un botón que dice **Run SE_CadLinter**. Púlsalo.
5. Aparecerá una ventana con el resultado del análisis:
   - Si todo está bien, dirá "La auditoría de demo se ejecutó correctamente."
   - Si encuentra algún problema, te mostrará una lista con los hallazgos.

> **¡Ya está!** Has instalado y ejecutado SE_CadLinter correctamente.

---

## Si algo falla

| Problema | Qué hacer |
|---|---|
| Me sale "regasm.exe falló" | No ejecutaste `install.bat` como administrador. Cierra, haz clic derecho y elige "Ejecutar como administrador". |
| No veo la pestaña SE_CadLinter en Solid Edge | Cierra Solid Edge y ábrelo otra vez. Si sigue sin salir, vuelve a ejecutar `install.bat` como administrador. |
| Al pulsar el botón no pasa nada | Revisa los pasos del instalador. Puede que el add-in no se registrara bien. Vuelve a instalar. |
| Falla la restauración de paquetes NuGet al compilar | Revisa tu conexión a internet y que exista `nuget.config` en la raíz del proyecto (fija `nuget.org` como fuente). |
| El ZIP está vacío o no se genera | Revisa que el .NET SDK esté instalado. Abre una terminal y escribe `dotnet --version`. Si no sale un número, no está instalado. |

---

## Para desinstalar

Si en algún momento quieres quitar SE_CadLinter de un ordenador:

1. Ve a la carpeta donde extrajiste el ZIP (ej. `C:\SE_CadLinter`).
2. Abre **PowerShell como administrador** (tecla Windows → PowerShell → clic derecho → Ejecutar como administrador).
3. Escribe:
   ```
   cd "C:\SE_CadLinter"
   ```
4. Después escribe:
   ```
   .\install.ps1 -Uninstall
   ```
5. Ya está. La próxima vez que abras Solid Edge, la pestaña SE_CadLinter habrá desaparecido.
