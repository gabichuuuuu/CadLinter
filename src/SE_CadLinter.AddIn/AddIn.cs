// =============================================================================
// SE_CadLinter.AddIn — AddIn.cs
// =============================================================================
// Add-in COM para Solid Edge.
//
// Arquitectura:
//   • Implementa SolidEdgeFramework.ISolidEdgeAddIn.
//   • Se registra como servidor COM con CLSID propio.
//   • Solid Edge carga el add-in al iniciar, invoca OnConnection y,
//     para cada entorno (Part, Assembly, Draft, SheetMetal), OnConnectToEnvironment.
//   • En OnConnectToEnvironment se añade un botón a la barra de comandos del
//     entorno activo. Al pulsarlo se ejecuta AuditEngine sobre el documento activo.
//
// Limitaciones de la demo:
//   • La UI es un MessageBox simple. En una versión productiva se sustituye por
//     un formulario WinForms con DataGridView / TreeView de resultados.
//   • La creación de la barra de comandos usa reflection/dynamic para no depender
//     de versiones específicas del API de Solid Edge.
// =============================================================================

using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SE_CadLinter.AddIn.Composition;
using SE_CadLinter.AddIn.Services;
using SE_CadLinter.Core.Enums;
using SE_CadLinter.Core.Models;
using Microsoft.Extensions.Logging;

namespace SE_CadLinter.AddIn
{
    /// <summary>
    /// Punto de entrada del add-in de Solid Edge.
    /// </summary>
    [ComVisible(true)]
    [Guid("A1B2C3D4-E5F6-7890-ABCD-EF123456789A")]
    [ProgId("SE_CadLinter.AddIn")]
    public sealed class AddIn : SolidEdgeFramework.ISolidEdgeAddIn
    {
        // ------------------------------------------------------------------ Campos

        private object? _application;
        private AuditRunner? _runner;
        private ILogger<AddIn>? _logger;
        private bool _toolbarAdded;

        // ------------------------------------------------------------------ ISolidEdgeAddIn

        /// <inheritdoc/>
        public void OnConnection(
            object application,
            SolidEdgeFramework.SeConnectMode connectMode,
            SolidEdgeFramework.AddIn addInInstance)
        {
            _application = application ?? throw new ArgumentNullException(nameof(application));

            try
            {
                var bootstrap = new AddInBootstrap(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
                _runner = bootstrap.CreateRunner();
                _logger = bootstrap.LoggerFactory.CreateLogger<AddIn>();

                _logger.LogInformation(
                    "SE_CadLinter.AddIn conectado a Solid Edge (modo {ConnectMode}).",
                    connectMode);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error al inicializar SE_CadLinter:\n{ex.Message}",
                    "SE_CadLinter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <inheritdoc/>
        public void OnDisconnection(SolidEdgeFramework.SeDisconnectMode disconnectMode)
        {
            _logger?.LogInformation(
                "SE_CadLinter.AddIn desconectado de Solid Edge (modo {DisconnectMode}).",
                disconnectMode);

            _application = null;
            _runner = null;
        }

        /// <inheritdoc/>
        public void OnConnectToEnvironment(
            string envCatID,
            object environment,
            bool firstTime)
        {
            _logger?.LogInformation(
                "SE_CadLinter.AddIn conectado al entorno {EnvCatID}.",
                envCatID);

            try
            {
                AddToolbarButton(envCatID);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error al crear el botón de SE_CadLinter.");
            }
        }

        // ------------------------------------------------------------------ UI

        /// <summary>
        /// Añade un botón "Run SE_CadLinter" a la barra de comandos del entorno
        /// activo usando reflection sobre el objeto Application de Solid Edge.
        /// </summary>
        private void AddToolbarButton(string envCatID)
        {
            if (_application == null || _toolbarAdded)
                return;

            // Ejemplo mínimo: intenta obtener CommandBars y añadir un botón.
            // En una implementación real se usa el API concreto de Solid Edge
            // (p.ej. Application.CommandBars.Add) y se asigna un evento Click.
            dynamic app = _application;
            try
            {
                var commandBars = app.CommandBars;

                // Evitar duplicados si la barra ya existe.
                dynamic? existing = null;
                foreach (var bar in commandBars)
                {
                    if (bar.Name == "SE_CadLinter")
                    {
                        existing = bar;
                        break;
                    }
                }

                var toolbar = existing ?? commandBars.Add(
                    Name: "SE_CadLinter",
                    Position: 1); // msoBarTop

                var button = toolbar.Controls.Add(Type: 1); // msoControlButton
                button.Caption = "Run SE_CadLinter";
                button.Tag = "SE_CadLinter.RunAudit";
                button.OnAction = "!SE_CadLinter.AddIn.RunAudit";
                button.Visible = true;
                toolbar.Visible = true;

                _toolbarAdded = true;
                _logger?.LogInformation("Botón de SE_CadLinter añadido al entorno {EnvCatID}.", envCatID);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "No se pudo añadir la barra de comandos.");
            }
        }

        /// <summary>
        /// Punto de entrada invocado por Solid Edge cuando el usuario pulsa el
        /// botón del add-in. También puede llamarse desde macros.
        /// </summary>
        [ComVisible(true)]
        public void RunAudit()
        {
            if (_application == null || _runner == null)
            {
                MessageBox.Show(
                    "SE_CadLinter no está conectado a Solid Edge.",
                    "SE_CadLinter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var context = BuildContext(_application);
                var results = _runner.Run(context);
                ShowResults(results);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error al ejecutar la auditoría.");
                MessageBox.Show(
                    $"Error al ejecutar la auditoría:\n{ex.Message}",
                    "SE_CadLinter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ------------------------------------------------------------------ Helpers

        /// <summary>
        /// Construye el <see cref="AuditContext"/> a partir de la aplicación activa
        /// de Solid Edge usando dynamic para evitar dependencias rígidas con el API.
        /// </summary>
        private static AuditContext BuildContext(object application)
        {
            dynamic app = application;
            dynamic doc = app.ActiveDocument;

            string docName = doc?.Name ?? "Unknown";
            string docPath = doc?.FullName ?? string.Empty;
            TargetEntity docType = ResolveDocumentType(doc);

            return new AuditContext(
                application:  application,
                document:     doc,
                documentType: docType,
                documentName: docName,
                documentPath: docPath);
        }

        /// <summary>
        /// Resuelve el <see cref="TargetEntity"/> a partir del tipo de documento
        /// de Solid Edge.
        /// </summary>
        private static TargetEntity ResolveDocumentType(dynamic? document)
        {
            if (document == null)
                return TargetEntity.None;

            try
            {
                string type = document.Type.ToString();
                return type switch
                {
                    "igPartDocument"      => TargetEntity.Part,
                    "igAssemblyDocument"  => TargetEntity.Assembly,
                    "igSheetMetalDocument"=> TargetEntity.SheetMetal,
                    "igDraftDocument"     => TargetEntity.Draft,
                    _                     => TargetEntity.None
                };
            }
            catch
            {
                return TargetEntity.None;
            }
        }

        /// <summary>
        /// Muestra los resultados de la auditoría en un cuadro de diálogo simple.
        /// </summary>
        private static void ShowResults(System.Collections.Generic.IReadOnlyList<ValidationResult> results)
        {
            if (results.Count == 0)
            {
                MessageBox.Show(
                    "No se encontraron hallazgos.",
                    "SE_CadLinter — Resultado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var summary = $"Hallazgos encontrados: {results.Count}\n\n";
            foreach (var result in results)
            {
                summary += $"[{result.Severity}] {result.RuleId}: {result.Message}\n";
            }

            MessageBox.Show(
                summary,
                "SE_CadLinter — Resultado",
                MessageBoxButtons.OK,
                results[0].Severity == SeverityLevel.Error
                    ? MessageBoxIcon.Error
                    : MessageBoxIcon.Warning);
        }
    }
}
