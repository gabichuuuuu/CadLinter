// =============================================================================
// SE_CadLinter.Core — Models/ValidationResult.cs
// =============================================================================
// Representa un único hallazgo generado por una regla de auditoría.
//
// Principios de diseño:
//   • Inmutabilidad total: el constructor es privado; la creación pasa por
//     métodos de fábrica estáticos que validan los argumentos.
//   • Dos fábricas diferenciadas: Create() para hallazgos normales y
//     FromException() para fallos internos de reglas (capturados por el motor).
//   • ObjectId/ObjectName: reservados para interacción UI futura (seleccionar
//     el objeto COM afectado en el árbol de Solid Edge).
//   • TimestampUtc: permite ordenación cronológica y auditoría de logs.
// =============================================================================

using System;
using SE_CadLinter.Core.Abstractions;
using SE_CadLinter.Core.Enums;

namespace SE_CadLinter.Core.Models
{
    /// <summary>
    /// Registro inmutable de un hallazgo de auditoría: empaqueta la regla
    /// infractora, el mensaje, la pieza afectada y el objeto COM implicado.
    /// </summary>
    public sealed class ValidationResult
    {
        // ------------------------------------------------------------------ Constructor privado

        private ValidationResult(
            string       ruleId,
            string       ruleName,
            SeverityLevel severity,
            string       message,
            string       documentName,
            string       documentPath,
            string?      objectId,
            string?      objectName)
        {
            RuleId       = ruleId       ?? string.Empty;
            RuleName     = ruleName     ?? string.Empty;
            Severity     = severity;
            Message      = message      ?? string.Empty;
            DocumentName = documentName ?? string.Empty;
            DocumentPath = documentPath ?? string.Empty;
            ObjectId     = objectId     ?? string.Empty;
            ObjectName   = objectName   ?? string.Empty;
            TimestampUtc = DateTime.UtcNow;
        }

        // ------------------------------------------------------------------ Propiedades

        /// <summary>
        /// Identificador de la regla que generó el hallazgo.
        /// Coincide con <see cref="IRule.Id"/> y con la clave en el JSON de config.
        /// </summary>
        public string RuleId { get; }

        /// <summary>Nombre legible de la regla, para mostrar en reportes.</summary>
        public string RuleName { get; }

        /// <summary>Nivel de severidad del hallazgo.</summary>
        public SeverityLevel Severity { get; }

        /// <summary>
        /// Mensaje descriptivo del hallazgo, listo para mostrarse al usuario.
        /// Debe ser autocontenido: incluir qué falló y, si aplica, el valor encontrado
        /// frente al valor esperado.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Nombre del archivo del documento auditado (pieza afectada).
        /// </summary>
        public string DocumentName { get; }

        /// <summary>Ruta completa al archivo del documento auditado.</summary>
        public string DocumentPath { get; }

        /// <summary>
        /// Identificador del objeto COM específico que incumple la regla
        /// (p.ej. ID de una variable, un cuerpo sólido, una hoja de plano).
        /// Vacío cuando el hallazgo afecta al documento en su conjunto.
        /// <para>
        /// Reservado para interacción UI futura: selección del objeto
        /// en el árbol de PathFinder de Solid Edge o zoom automático.
        /// </para>
        /// </summary>
        public string ObjectId { get; }

        /// <summary>
        /// Nombre descriptivo y legible del objeto afectado.
        /// Complemento de <see cref="ObjectId"/> para los casos en que el ID
        /// no es significativo para el usuario.
        /// </summary>
        public string ObjectName { get; }

        /// <summary>
        /// Marca temporal UTC del momento en que se generó el hallazgo.
        /// Útil para ordenar resultados cronológicamente y para auditoría de logs.
        /// </summary>
        public DateTime TimestampUtc { get; }

        // ------------------------------------------------------------------ Fábricas estáticas

        /// <summary>
        /// Crea un hallazgo estándar a partir de la regla y el contexto activos.
        /// <para>
        /// Respeta <see cref="IRule.SeverityOverride"/>: si la regla expone una
        /// sobreescritura de severidad configurada, se usa esa en lugar de
        /// <see cref="IRule.Severity"/>.
        /// </para>
        /// </summary>
        /// <param name="rule">Regla que detectó el incumplimiento.</param>
        /// <param name="context">Contexto de auditoría en que se ejecutó la regla.</param>
        /// <param name="message">Descripción clara del problema encontrado.</param>
        /// <param name="objectId">
        /// ID del objeto COM afectado. Pasar <c>null</c> si el hallazgo aplica
        /// al documento completo.
        /// </param>
        /// <param name="objectName">
        /// Nombre del objeto afectado. Pasar <c>null</c> si aplica al documento completo.
        /// </param>
        /// <returns>Instancia inmutable de <see cref="ValidationResult"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Si <paramref name="rule"/> o <paramref name="context"/> son <c>null</c>.
        /// </exception>
        public static ValidationResult Create(
            IRule        rule,
            AuditContext context,
            string       message,
            string?      objectId   = null,
            string?      objectName = null)
        {
            if (rule    == null) throw new ArgumentNullException(nameof(rule));
            if (context == null) throw new ArgumentNullException(nameof(context));

            return new ValidationResult(
                ruleId:       rule.Id,
                ruleName:     rule.Name,
                severity:     rule.SeverityOverride ?? rule.Severity,
                message:      message,
                documentName: context.DocumentName,
                documentPath: context.DocumentPath,
                objectId:     objectId,
                objectName:   objectName);
        }

        /// <summary>
        /// Crea un hallazgo de tipo <see cref="SeverityLevel.Error"/> a partir de una
        /// excepción no controlada lanzada durante la ejecución de una regla.
        /// <para>
        /// Este método es usado exclusivamente por el <c>AuditEngine</c> para garantizar
        /// que un fallo interno no detenga la auditoría completa.
        /// </para>
        /// </summary>
        /// <param name="rule">Regla que lanzó la excepción.</param>
        /// <param name="context">Contexto de auditoría en que ocurrió el fallo.</param>
        /// <param name="exception">Excepción capturada por el motor.</param>
        /// <returns>Instancia inmutable con severidad <see cref="SeverityLevel.Error"/>.</returns>
        /// <exception cref="ArgumentNullException">Si algún parámetro es <c>null</c>.</exception>
        public static ValidationResult FromException(
            IRule        rule,
            AuditContext context,
            Exception    exception)
        {
            if (rule      == null) throw new ArgumentNullException(nameof(rule));
            if (context   == null) throw new ArgumentNullException(nameof(context));
            if (exception == null) throw new ArgumentNullException(nameof(exception));

            var message =
                $"[ERROR INTERNO] La regla '{rule.Id}' terminó con una excepción inesperada: " +
                $"{exception.GetType().Name} — {exception.Message}. " +
                $"Consulte los logs para el stack trace completo.";

            return new ValidationResult(
                ruleId:       rule.Id,
                ruleName:     rule.Name,
                severity:     SeverityLevel.Error,
                message:      message,
                documentName: context.DocumentName,
                documentPath: context.DocumentPath,
                objectId:     string.Empty,
                objectName:   string.Empty);
        }

        // ------------------------------------------------------------------ Overrides

        /// <inheritdoc/>
        public override string ToString()
            => $"[{Severity}] {RuleId} | {DocumentName} | {Message}";
    }
}
