// =============================================================================
// SE_CadLinter.Rules — Metadata/DemoRuleSettings.cs
// =============================================================================
// Settings de ejemplo para la regla SE-DEMO-001.
//
// Esta clase demuestra cómo una regla concreta extiende RuleSettings para
// recibir parámetros propios desde el archivo JSON de configuración.
// =============================================================================

using SE_CadLinter.Core.Configuration;

namespace SE_CadLinter.Rules.Metadata
{
    /// <summary>
    /// Configuración específica de la regla de demo SE-DEMO-001.
    /// </summary>
    public sealed class DemoRuleSettings : RuleSettings
    {
        /// <summary>
        /// Mensaje informativo que se muestra cuando la regla se ejecuta
        /// correctamente y no encuentra problemas.
        /// </summary>
        public string SuccessMessage { get; set; } = "La auditoría de demo se ejecutó correctamente.";
    }
}
