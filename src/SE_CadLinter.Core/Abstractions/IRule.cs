// =============================================================================
// SE_CadLinter.Core — Abstractions/IRule.cs
// =============================================================================
// Contrato base que debe implementar TODA regla de auditoría.
//
// Principios de diseño:
//   • La interfaz es intencionalmente agnóstica: no sabe qué audita ni cómo.
//   • Los parámetros propios de cada regla (tolerancias, listas blancas, etc.)
//     NO pertenecen a esta interfaz. Se inyectan por constructor vía
//     IOptions<TSettings>, manteniendo IRule estable ante nuevas reglas.
//   • El motor (AuditEngine) trabaja exclusivamente contra esta interfaz.
//     Añadir una regla nueva nunca requiere modificar el motor (OCP).
//   • IsEnabled expone el estado de activación de la regla, leído de config;
//     el motor la omite sin ejecutarla si devuelve false.
// =============================================================================

using System.Collections.Generic;
using SE_CadLinter.Core.Enums;
using SE_CadLinter.Core.Models;

namespace SE_CadLinter.Core.Abstractions
{
    /// <summary>
    /// Contrato que debe implementar toda regla de auditoría del CAD Linter.
    /// <para>
    /// El motor (<see cref="Engine.AuditEngine"/>) trabaja exclusivamente contra
    /// esta interfaz, garantizando desacoplamiento total respecto a las reglas
    /// concretas. Añadir o eliminar reglas nunca requiere modificar el motor.
    /// </para>
    /// <para>
    /// <b>Parámetros específicos de regla</b> (tolerancias, whitelists, booleanos):
    /// se inyectan por constructor vía <c>IOptions&lt;TSettings&gt;</c>, bindeado
    /// desde el archivo JSON de configuración. Esta interfaz permanece estable.
    /// </para>
    /// </summary>
    public interface IRule
    {
        // ------------------------------------------------------------------ Identidad

        /// <summary>
        /// Identificador único y estable de la regla.
        /// <para>
        /// Convención: <c>SE-&lt;CATEGORÍA&gt;-&lt;NÚMERO_3_DÍGITOS&gt;</c><br/>
        /// Ejemplos: <c>"SE-META-001"</c>, <c>"SE-MASS-001"</c>, <c>"SE-PROP-003"</c>.
        /// </para>
        /// <para>
        /// Este ID actúa como clave en el archivo JSON de configuración y como
        /// referencia en la futura UI de reporte. No debe cambiar una vez publicada
        /// la regla; cambiar el ID rompe la configuración existente.
        /// </para>
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Nombre corto y legible por humanos.
        /// Se muestra en la cabecera del reporte.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Descripción de qué verifica la regla y por qué es relevante.
        /// Se muestra en la UI de reporte y en la ayuda contextual.
        /// </summary>
        string Description { get; }

        // ------------------------------------------------------------------ Clasificación

        /// <summary>
        /// Nivel de severidad por defecto cuando la regla detecta un incumplimiento.
        /// <para>
        /// Este valor representa la severidad intrínseca de la regla y no debe
        /// depender de la configuración externa. La sobreescritura configurada
        /// se aplica en <see cref="SeverityOverride"/>.
        /// </para>
        /// </summary>
        SeverityLevel Severity { get; }

        /// <summary>
        /// Sobreescritura de severidad proveniente de la configuración JSON.
        /// <para>
        /// Si es <c>null</c>, el motor y las fábricas de resultados usan
        /// <see cref="Severity"/>. Si tiene valor, ese valor prevalece.
        /// Centraliza la lógica de override para que cada regla no tenga que
        /// implementarla en su getter de <see cref="Severity"/>.
        /// </para>
        /// </summary>
        SeverityLevel? SeverityOverride { get; }

        /// <summary>
        /// Tipo(s) de documento de Solid Edge a los que aplica esta regla.
        /// <para>
        /// El motor compara este valor con <see cref="AuditContext.DocumentType"/>
        /// mediante una operación bit a bit. Si no hay solape, la regla se omite
        /// sin ejecutarse, evitando casteados incorrectos.
        /// </para>
        /// <example>
        /// Una regla que aplica a Part y SheetMetal:
        /// <code>public TargetEntity Target =&gt; TargetEntity.Part | TargetEntity.SheetMetal;</code>
        /// </example>
        /// </summary>
        TargetEntity Target { get; }

        // ------------------------------------------------------------------ Estado

        /// <summary>
        /// Indica si la regla está activa.
        /// <para>
        /// El valor debe derivarse de <see cref="Configuration.RuleSettings.Enabled"/>
        /// inyectado desde el archivo de configuración. Las reglas deshabilitadas
        /// son ignoradas por el motor sin ser instanciadas en la ejecución.
        /// </para>
        /// </summary>
        bool IsEnabled { get; }

        // ------------------------------------------------------------------ Ejecución

        /// <summary>
        /// Ejecuta la lógica de validación sobre el documento activo encapsulado
        /// en <paramref name="context"/> y devuelve los hallazgos encontrados.
        /// </summary>
        /// <param name="context">
        /// Contexto de auditoría que provee el documento, sus metadatos y el logger.
        /// El motor garantiza que <see cref="AuditContext.DocumentType"/> solapa con
        /// <see cref="Target"/> antes de invocar este método.
        /// </param>
        /// <returns>
        /// Secuencia (posiblemente vacía) de <see cref="ValidationResult"/>.
        /// <list type="bullet">
        ///   <item>Retorno vacío → el documento supera la comprobación.</item>
        ///   <item>Un documento puede generar N hallazgos para una misma regla
        ///   (ej. varias variables sin nombre estándar).</item>
        ///   <item>Nunca retornar <c>null</c>; usar
        ///   <c>Enumerable.Empty&lt;ValidationResult&gt;()</c> o
        ///   <c>yield break</c> si no hay hallazgos.</item>
        /// </list>
        /// </returns>
        /// <remarks>
        /// Toda excepción no controlada será capturada por el motor y convertida
        /// en un <see cref="ValidationResult"/> de severidad
        /// <see cref="SeverityLevel.Error"/> vía
        /// <see cref="ValidationResult.FromException"/>. La auditoría continúa
        /// con las reglas restantes.
        /// </remarks>
        IEnumerable<ValidationResult> Execute(AuditContext context);
    }
}
