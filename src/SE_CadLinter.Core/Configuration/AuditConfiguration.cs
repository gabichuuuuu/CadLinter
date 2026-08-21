// =============================================================================
// SE_CadLinter.Core — Configuration/AuditConfiguration.cs
// =============================================================================
// Modelo raíz del archivo de configuración del CAD Linter.
//
// Mapea directamente la estructura del archivo rules.config.json y puede
// bindearse con IConfiguration.GetSection(AuditConfiguration.SectionKey).
// =============================================================================

using System.Collections.Generic;

namespace SE_CadLinter.Core.Configuration
{
    /// <summary>
    /// Raíz del modelo de configuración del CAD Linter, diseñada para ser
    /// bindeada directamente desde JSON usando el Options Pattern.
    /// <para>
    /// Estructura esperada en el archivo JSON:
    /// <code>
    /// {
    ///   "SE_CadLinter": {
    ///     "Rules": {
    ///       "SE-META-001": { "enabled": true,  "severityOverride": null },
    ///       "SE-MASS-001": { "enabled": true,  "severityOverride": "Warning" },
    ///       "SE-PROP-001": { "enabled": false }
    ///     }
    ///   }
    /// }
    /// </code>
    /// </para>
    /// <para>
    /// Las reglas con parámetros específicos extienden esta estructura añadiendo
    /// propiedades adicionales en su sección. El binding de cada subclase de
    /// <see cref="RuleSettings"/> se registra individualmente en
    /// <see cref="Composition.ServiceCollectionExtensions.AddRule{TRule, TSettings}"/>.
    /// </para>
    /// </summary>
    public sealed class AuditConfiguration
    {
        // ------------------------------------------------------------------ Constantes

        /// <summary>
        /// Nombre de la sección raíz en el archivo de configuración.
        /// Usar como argumento de <c>IConfiguration.GetSection()</c>.
        /// </summary>
        public const string SectionKey = "SE_CadLinter";

        // ------------------------------------------------------------------ Propiedades

        /// <summary>
        /// Configuraciones de reglas indexadas por <see cref="Abstractions.IRule.Id"/>.
        /// <para>
        /// Permite habilitar/deshabilitar y sobreescribir la severidad de cualquier
        /// regla sin recompilar la solución.
        /// </para>
        /// <para>
        /// Para acceder a la configuración de una regla concreta:
        /// <code>
        /// if (config.Rules.TryGetValue("SE-META-001", out var settings))
        ///     bool enabled = settings.Enabled;
        /// </code>
        /// </para>
        /// </summary>
        public Dictionary<string, RuleSettings> Rules { get; set; }
            = new Dictionary<string, RuleSettings>();
    }
}
