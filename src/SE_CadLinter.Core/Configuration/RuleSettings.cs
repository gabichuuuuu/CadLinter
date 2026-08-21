// =============================================================================
// SE_CadLinter.Core — Configuration/RuleSettings.cs
// =============================================================================
// Clase base de configuración para todas las reglas.
//
// Patrón de uso (Options Pattern):
//   • Cada regla declara una clase de settings propia que hereda de RuleSettings:
//       public class MassCheckSettings : RuleSettings
//       {
//           public double MaxMassKg  { get; set; } = 50.0;
//           public bool   AllowAny   { get; set; } = false;
//       }
//   • En el JSON de configuración, la sección anidada bajo el Id de la regla
//     incluye las propiedades base (enabled, severityOverride) + las específicas.
//   • La regla recibe IOptions<MassCheckSettings> por constructor.
//   • IsEnabled y Severity son leídos directamente de estas settings, no
//     hardcodeados en la implementación de la regla.
// =============================================================================

using SE_CadLinter.Core.Enums;

namespace SE_CadLinter.Core.Configuration
{
    /// <summary>
    /// Configuración base que toda regla puede recibir desde el archivo JSON.
    /// <para>
    /// Las reglas concretas crean su propia subclase añadiendo los parámetros
    /// específicos (tolerancias, listas blancas, expresiones regulares, etc.).
    /// </para>
    /// <para>
    /// Ejemplo de sección JSON para una regla hipotética:
    /// <code>
    /// "SE-META-001": {
    ///   "enabled": true,
    ///   "severityOverride": "Warning"
    /// }
    /// </code>
    /// </para>
    /// </summary>
    public class RuleSettings
    {
        /// <summary>
        /// Controla si la regla está activa.
        /// <c>true</c> por defecto; deshabilitar una regla la excluye de la
        /// ejecución sin necesidad de desinstalarla.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Sobreescritura de la severidad definida en el código de la regla.
        /// <para>
        /// Si es <c>null</c> (por defecto), la regla usa su severidad interna.
        /// Permite ajustar el nivel de un hallazgo sin tocar el código fuente;
        /// por ejemplo, bajar un Error a Warning en entornos de desarrollo.
        /// </para>
        /// </summary>
        public SeverityLevel? SeverityOverride { get; set; } = null;
    }
}
