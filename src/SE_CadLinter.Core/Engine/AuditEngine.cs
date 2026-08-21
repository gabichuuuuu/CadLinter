// =============================================================================
// SE_CadLinter.Core — Engine/AuditEngine.cs
// =============================================================================
// Motor central del CAD Linter.
//
// Responsabilidades únicas:
//   1. Filtrar las reglas inaplicables (deshabilitadas o de otro tipo de doc).
//   2. Ejecutar las reglas aplicables en secuencia.
//   3. Aislar las excepciones por regla: un fallo interno nunca detiene la
//      auditoría completa; se convierte en un ValidationResult de nivel Error.
//   4. Devolver los resultados consolidados, ordenados por severidad descendente.
//
// Principios respetados:
//   • OCP: añadir/eliminar reglas no requiere modificar esta clase.
//   • DIP: el motor depende de IRule (abstracción), nunca de implementaciones.
//   • SRP: el motor orquesta; no valida nada por sí mismo.
// =============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using SE_CadLinter.Core.Abstractions;
using SE_CadLinter.Core.Enums;
using SE_CadLinter.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace SE_CadLinter.Core.Engine
{
    /// <summary>
    /// Motor central del CAD Linter. Orquesta la ejecución de todas las reglas
    /// registradas y devuelve la lista consolidada de hallazgos.
    /// <para>
    /// El motor es completamente agnóstico respecto a las reglas que ejecuta:
    /// no referencia ninguna implementación concreta. Toda la lógica de
    /// auditoría reside en las implementaciones de <see cref="IRule"/>.
    /// </para>
    /// <para>
    /// <b>Aislamiento de fallos:</b> la ejecución de cada regla está envuelta en
    /// un try/catch independiente. Un fallo en una regla nunca aborta la auditoría;
    /// la excepción se convierte en un <see cref="ValidationResult"/> de severidad
    /// <see cref="SeverityLevel.Error"/> y el motor continúa con las restantes.
    /// </para>
    /// </summary>
    public sealed class AuditEngine
    {
        // ------------------------------------------------------------------ Campos

        private readonly IReadOnlyList<IRule>    _rules;
        private readonly ILogger<AuditEngine>    _logger;

        // ------------------------------------------------------------------ Constructor

        /// <summary>
        /// Inicializa el motor con la colección de reglas a ejecutar.
        /// </summary>
        /// <param name="rules">
        /// Colección de reglas registradas. El motor filtra automáticamente las
        /// deshabilitadas y las que no aplican al tipo de documento.
        /// En proyectos que usan DI, esta colección la resuelve el contenedor
        /// al registrar múltiples implementaciones de <see cref="IRule"/>.
        /// No debe ser <c>null</c>.
        /// </param>
        /// <param name="logger">
        /// Logger opcional. Si es <c>null</c> se usa <see cref="NullLogger{T}"/>
        /// para evitar null-checks internos.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Si <paramref name="rules"/> es <c>null</c>.
        /// </exception>
        public AuditEngine(IEnumerable<IRule> rules, ILogger<AuditEngine>? logger = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            // Materializar la enumeración una sola vez para evitar enumeraciones múltiples.
            _rules  = new List<IRule>(rules).AsReadOnly();
            _logger = logger ?? NullLogger<AuditEngine>.Instance;
        }

        // ------------------------------------------------------------------ API pública

        /// <summary>
        /// Ejecuta todas las reglas aplicables al documento encapsulado en
        /// <paramref name="context"/> y devuelve la lista de hallazgos ordenados
        /// por severidad descendente.
        /// </summary>
        /// <param name="context">
        /// Contexto de auditoría que contiene el documento activo y sus metadatos.
        /// No debe ser <c>null</c>.
        /// </param>
        /// <returns>
        /// Lista de solo lectura con todos los <see cref="ValidationResult"/> generados.
        /// Ordenada por <see cref="SeverityLevel"/> descendente y, a igualdad de
        /// severidad, por <see cref="IRule.Id"/> ascendente.
        /// Una lista vacía indica que el documento supera todas las comprobaciones activas.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Si <paramref name="context"/> es <c>null</c>.
        /// </exception>
        public IReadOnlyList<ValidationResult> Run(AuditContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            _logger.LogInformation(
                "Iniciando auditoría — Documento: '{DocumentName}' | Tipo: {DocumentType} | " +
                "Reglas registradas: {TotalRules}.",
                context.DocumentName,
                context.DocumentType,
                _rules.Count);

            var results = new List<ValidationResult>();

            foreach (var rule in _rules)
            {
                // ── PASO 1: Filtro de habilitación ────────────────────────────────
                if (!rule.IsEnabled)
                {
                    _logger.LogDebug(
                        "Regla '{RuleId}' omitida — deshabilitada por configuración.",
                        rule.Id);
                    continue;
                }

                // ── PASO 2: Filtro de tipo de documento ───────────────────────────
                if (!context.Matches(rule.Target))
                {
                    _logger.LogDebug(
                        "Regla '{RuleId}' omitida — su objetivo [{Target}] no aplica " +
                        "al tipo de documento [{DocumentType}].",
                        rule.Id,
                        rule.Target,
                        context.DocumentType);
                    continue;
                }

                // ── PASO 3: Ejecución aislada ─────────────────────────────────────
                _logger.LogDebug(
                    "Ejecutando regla '{RuleId}' ({RuleName})…",
                    rule.Id,
                    rule.Name);

                try
                {
                    var ruleResults = rule.Execute(context);

                    // Materializamos aquí para detectar errores en enumeraciones lazy
                    // y para enumerar la secuencia una sola vez.
                    if (ruleResults != null)
                    {
                        foreach (var result in ruleResults)
                        {
                            // Ignorar resultados null defensivamente; una regla
                            // mal implementada no debe hacer fallar el motor.
                            if (result != null)
                                results.Add(result);
                        }
                    }

                    _logger.LogDebug("Regla '{RuleId}' completada sin excepciones.", rule.Id);
                }
                catch (Exception ex)
                {
                    // ── PASO 4: Aislamiento — la excepción NO se propaga ──────────
                    // Se registra el stack trace completo para diagnóstico y se
                    // convierte en un resultado de Error para el reporte.
                    _logger.LogError(
                        ex,
                        "La regla '{RuleId}' terminó con una excepción inesperada. " +
                        "La auditoría continúa con las demás reglas.",
                        rule.Id);

                    results.Add(ValidationResult.FromException(rule, context, ex));
                }
            }

            // ── PASO 5: Ordenar — Error > Warning > Info; luego por RuleId ────────
            results.Sort((a, b) =>
            {
                // Severidad descendente
                var bySeverity = b.Severity.CompareTo(a.Severity);
                if (bySeverity != 0)
                    return bySeverity;

                // Desempate: RuleId ascendente (orden estable y predecible)
                return string.Compare(a.RuleId, b.RuleId, StringComparison.Ordinal);
            });

            _logger.LogInformation(
                "Auditoría completada — Total hallazgos: {TotalResults} " +
                "(Errores: {Errors} | Advertencias: {Warnings} | Info: {Infos}).",
                results.Count,
                results.Count(r => r.Severity == SeverityLevel.Error),
                results.Count(r => r.Severity == SeverityLevel.Warning),
                results.Count(r => r.Severity == SeverityLevel.Info));

            return results.AsReadOnly();
        }

        // ------------------------------------------------------------------ Propiedades informativas

        /// <summary>
        /// Número total de reglas registradas (habilitadas y deshabilitadas).
        /// </summary>
        public int RuleCount => _rules.Count;

        /// <summary>
        /// Número de reglas actualmente habilitadas
        /// (<see cref="IRule.IsEnabled"/> = <c>true</c>).
        /// </summary>
        public int EnabledRuleCount => _rules.Count(r => r.IsEnabled);
    }
}
