// =============================================================================
// SE_CadLinter.Core — Enums/SeverityLevel.cs
// =============================================================================
// Nivel de severidad de un hallazgo de auditoría.
// Ordenado de menor a mayor impacto para permitir comparaciones numéricas
// y filtros del tipo "mostrar solo Error o superior".
// =============================================================================

namespace SE_CadLinter.Core.Enums
{
    /// <summary>
    /// Clasifica el impacto de un hallazgo de auditoría.
    /// Los valores numéricos son intencionados: permiten ordenar y filtrar
    /// sin conversiones adicionales.
    /// </summary>
    public enum SeverityLevel
    {
        /// <summary>
        /// Hallazgo informativo. No requiere acción obligatoria pero puede ser
        /// relevante para buenas prácticas o trazabilidad.
        /// </summary>
        Info = 0,

        /// <summary>
        /// Advertencia. La condición podría causar problemas downstream; se
        /// recomienda revisión aunque no bloquea el flujo de trabajo.
        /// </summary>
        Warning = 1,

        /// <summary>
        /// Error. Incumplimiento crítico que debe corregirse antes de continuar.
        /// También se usa para empaquetar excepciones internas del motor.
        /// </summary>
        Error = 2
    }
}
