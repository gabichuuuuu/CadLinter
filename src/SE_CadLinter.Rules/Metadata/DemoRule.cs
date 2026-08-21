// =============================================================================
// SE_CadLinter.Rules — Metadata/DemoRule.cs
// =============================================================================
// Regla de demostración SE-DEMO-001.
//
// Propósito: verificar que el flujo AddIn → Core → Regla funciona end-to-end.
// Esta regla no depende de tipos COM de Solid Edge; solo lee metadatos del
// contexto (nombre del documento) y emite un resultado informativo.
//
// En una regla real, aquí se castearía context.Document al tipo COM concreto
// (p.ej. SolidEdgeFramework.Application / SolidEdgePart.PartDocument).
// =============================================================================

using System;
using System.Collections.Generic;
using SE_CadLinter.Core.Abstractions;
using SE_CadLinter.Core.Configuration;
using SE_CadLinter.Core.Enums;
using SE_CadLinter.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SE_CadLinter.Rules.Metadata
{
    /// <summary>
    /// Regla de demostración que comprueba que el contexto de auditoría contiene
    /// un nombre de documento. Sirve para validar la integración del add-in.
    /// </summary>
    public sealed class DemoRule : IRule
    {
        private readonly DemoRuleSettings _settings;
        private readonly ILogger<DemoRule> _logger;

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="DemoRule"/>.
        /// </summary>
        /// <param name="options">Configuración de la regla desde JSON.</param>
        /// <param name="logger">Logger opcional.</param>
        public DemoRule(IOptions<DemoRuleSettings> options, ILogger<DemoRule>? logger = null)
        {
            _settings = options?.Value ?? new DemoRuleSettings();
            _logger   = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<DemoRule>.Instance;
        }

        /// <inheritdoc/>
        public string Id => "SE-DEMO-001";

        /// <inheritdoc/>
        public string Name => "Regla de demostración";

        /// <inheritdoc/>
        public string Description => "Regla de prueba para verificar la integración del add-in con Solid Edge.";

        /// <inheritdoc/>
        public SeverityLevel Severity => SeverityLevel.Info;

        /// <inheritdoc/>
        public SeverityLevel? SeverityOverride => _settings.SeverityOverride;

        /// <inheritdoc/>
        public TargetEntity Target => TargetEntity.All;

        /// <inheritdoc/>
        public bool IsEnabled => _settings.Enabled;

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Execute(AuditContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            _logger.LogInformation("Ejecutando SE-DEMO-001 sobre '{DocumentName}'", context.DocumentName);

            if (string.IsNullOrWhiteSpace(context.DocumentName))
            {
                yield return ValidationResult.Create(
                    this,
                    context,
                    "El documento activo no tiene un nombre válido.",
                    objectId:   null,
                    objectName: context.DocumentName);
            }
            else
            {
                yield return ValidationResult.Create(
                    this,
                    context,
                    _settings.SuccessMessage,
                    objectId:   null,
                    objectName: context.DocumentName);
            }
        }
    }
}
