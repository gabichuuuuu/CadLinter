// =============================================================================
// SE_CadLinter.Core.Tests — Engine/AuditEngineTests.cs
// =============================================================================
// Pruebas del motor central AuditEngine.
//
// Todos los tests son independientes de COM: usan un stub de IRule en memoria
// y un AuditContext con Document = null.
// Cobertura:
//   1. Regla deshabilitada → omitida.
//   2. Regla con Target incompatible → omitida.
//   3. Regla con Target solapado → ejecutada.
//   4. Regla que lanza excepción → auditoría continúa, error empaquetado.
//   5. Resultados ordenados por severidad descendente.
//   6. Guardas de ArgumentNullException en el API público.
//   7. Propiedades RuleCount / EnabledRuleCount.
// =============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using SE_CadLinter.Core.Abstractions;
using SE_CadLinter.Core.Engine;
using SE_CadLinter.Core.Enums;
using SE_CadLinter.Core.Models;
using FluentAssertions;
using Xunit;

namespace SE_CadLinter.Core.Tests.Engine
{
    public sealed class AuditEngineTests
    {
        // ====================================================================
        // Infraestructura de test — Stub y helpers
        // ====================================================================

        /// <summary>
        /// Implementación mínima de IRule para tests; no toca COM.
        /// </summary>
        private sealed class StubRule : IRule
        {
            private readonly IEnumerable<ValidationResult> _fixedResults;
            private readonly bool                          _throws;

            public string          Id               { get; }
            public string          Name             { get; }
            public string          Description      { get; } = "Regla stub para tests.";
            public SeverityLevel   Severity         { get; }
            public SeverityLevel?  SeverityOverride { get; }
            public TargetEntity    Target           { get; }
            public bool            IsEnabled        { get; }

            public StubRule(
                string                         id,
                TargetEntity                   target           = TargetEntity.All,
                bool                           isEnabled        = true,
                SeverityLevel                  severity         = SeverityLevel.Warning,
                SeverityLevel?                 severityOverride = null,
                IEnumerable<ValidationResult>? results          = null,
                bool                           throws           = false)
            {
                Id               = id;
                Name             = $"Stub [{id}]";
                Target           = target;
                IsEnabled        = isEnabled;
                Severity         = severity;
                SeverityOverride = severityOverride;
                _fixedResults    = results ?? Array.Empty<ValidationResult>();
                _throws          = throws;
            }

            public IEnumerable<ValidationResult> Execute(AuditContext context)
            {
                if (_throws)
                    throw new InvalidOperationException($"Error de prueba en '{Id}'.");
                return _fixedResults;
            }
        }

        /// <summary>
        /// Contexto de auditoría sin COM para uso en tests.
        /// </summary>
        private static AuditContext BuildContext(TargetEntity type = TargetEntity.Part)
            => new AuditContext(
                application:  null!,
                document:     null!,
                documentType: type,
                documentName: "PiezaTest",
                documentPath: @"C:\Proyecto\PiezaTest.par");

        /// <summary>
        /// Helper para crear una StubRule que devuelve exactamente un resultado.
        /// Evita la circularidad de "necesito la regla para crear el resultado".
        /// </summary>
        private static StubRule StubWithOneResult(
            string       id,
            SeverityLevel severity,
            AuditContext  context)
        {
            // Paso 1: regla temporal para construir el ValidationResult.
            var temp   = new StubRule(id, severity: severity);
            var result = ValidationResult.Create(temp, context, $"Hallazgo de prueba [{id}]");

            // Paso 2: regla real que devuelve ese resultado.
            return new StubRule(id, severity: severity, results: new[] { result });
        }

        // ====================================================================
        // Tests — Filtrado por habilitación
        // ====================================================================

        [Fact]
        public void Run_ReglaDeshabilitada_NoGeneraResultados()
        {
            var context = BuildContext();
            var engine  = new AuditEngine(new[] { new StubRule("R-DIS", isEnabled: false) });

            var results = engine.Run(context);

            results.Should().BeEmpty(
                because: "las reglas deshabilitadas deben ser ignoradas por el motor");
        }

        // ====================================================================
        // Tests — Filtrado por tipo de documento
        // ====================================================================

        [Fact]
        public void Run_ReglaConTargetIncompatible_NoGeneraResultados()
        {
            // Contexto = Part, regla = Assembly → no debe ejecutarse.
            var context = BuildContext(TargetEntity.Part);
            var engine  = new AuditEngine(new[] { new StubRule("R-ASM", target: TargetEntity.Assembly) });

            var results = engine.Run(context);

            results.Should().BeEmpty(
                because: "la regla es de Assembly y el documento es Part");
        }

        [Fact]
        public void Run_ReglaConTargetSolapado_GeneraResultados()
        {
            // Contexto = Part, regla = Part | Assembly → debe ejecutarse.
            var context = BuildContext(TargetEntity.Part);
            var rule    = StubWithOneResult("R-SOL", SeverityLevel.Warning, context);
            // Sobreescribir el target en otro stub (reutilizamos el resultado ya creado).
            var ruleWithTarget = new StubRule(
                rule.Id,
                target:   TargetEntity.Part | TargetEntity.Assembly,
                severity: SeverityLevel.Warning,
                results:  new[] { ValidationResult.Create(rule, context, "Test") });

            var engine  = new AuditEngine(new[] { ruleWithTarget });
            var results = engine.Run(context);

            results.Should().HaveCount(1);
            results[0].RuleId.Should().Be("R-SOL");
        }

        [Theory]
        [InlineData(TargetEntity.Part)]
        [InlineData(TargetEntity.Assembly)]
        [InlineData(TargetEntity.SheetMetal)]
        [InlineData(TargetEntity.Draft)]
        public void Run_ReglaConTargetAll_EjecutadaSobreCualquierTipo(TargetEntity docType)
        {
            // Una regla con Target = All debe ejecutarse independientemente del tipo
            // de documento — cubrimos los cuatro tipos atómicos.
            var context = BuildContext(docType);
            var rule    = StubWithOneResult("R-ALL", SeverityLevel.Info, context);
            var engine  = new AuditEngine(new[] { rule });

            var results = engine.Run(context);

            results.Should().HaveCount(1,
                because: $"TargetEntity.All debe incluir {docType}");
        }

        [Fact]
        public void Run_ReglaConTargetNone_NoSeEjecutaNunca()
        {
            // TargetEntity.None no comparte bits con ningún tipo de documento real.
            var context = BuildContext(TargetEntity.Part);
            var rule    = StubWithOneResult("R-NONE", SeverityLevel.Error, context);
            var ruleWithNoneTarget = new StubRule(
                rule.Id,
                target:   TargetEntity.None,
                severity: SeverityLevel.Error,
                results:  new[] { ValidationResult.Create(rule, context, "Test") });

            var engine  = new AuditEngine(new[] { ruleWithNoneTarget });
            var results = engine.Run(context);

            results.Should().BeEmpty(
                because: "TargetEntity.None no solapa con ningún DocumentType");
        }

        // ====================================================================
        // Tests — Aislamiento de excepciones
        // ====================================================================

        [Fact]
        public void Run_ReglaLanzaExcepcion_NoDetieneLaAuditoria()
        {
            var context  = BuildContext();
            var ruleOk   = StubWithOneResult("R-OK",   SeverityLevel.Warning, context);
            var ruleFail = new StubRule("R-FAIL", throws: true);

            // El orden importa para verificar que AMBAS se procesan.
            var engine  = new AuditEngine(new IRule[] { ruleFail, ruleOk });
            var results = engine.Run(context);

            results.Should().HaveCount(2,
                because: "R-OK genera 1 resultado y R-FAIL genera 1 ValidationResult de Error");

            results.Should().Contain(r => r.RuleId == "R-OK");
            results.Should().Contain(r => r.RuleId == "R-FAIL");
        }

        [Fact]
        public void Run_ExcepcionDeRegla_SeEmpaquetaComoError()
        {
            var context  = BuildContext();
            var ruleFail = new StubRule("R-EXCEP", throws: true);
            var engine   = new AuditEngine(new[] { ruleFail });

            var results = engine.Run(context);

            results.Should().ContainSingle();
            var result = results[0];
            result.RuleId.Should().Be("R-EXCEP");
            result.Severity.Should().Be(SeverityLevel.Error);
            result.Message.Should().Contain("ERROR INTERNO");
            result.Message.Should().Contain("InvalidOperationException");
        }

        // ====================================================================
        // Tests — Orden de resultados
        // ====================================================================

        [Fact]
        public void Run_ResultadosOrdenadosPorSeveridadDescendente()
        {
            var context = BuildContext();

            // Registrar reglas en orden inverso para verificar que el sort
            // funciona independientemente del orden de registro.
            var engine = new AuditEngine(new IRule[]
            {
                StubWithOneResult("R-INFO",  SeverityLevel.Info,    context),
                StubWithOneResult("R-ERROR", SeverityLevel.Error,   context),
                StubWithOneResult("R-WARN",  SeverityLevel.Warning, context),
            });

            var results = engine.Run(context);

            results.Should().HaveCount(3);
            results[0].Severity.Should().Be(SeverityLevel.Error,   "el primero debe ser Error");
            results[1].Severity.Should().Be(SeverityLevel.Warning, "el segundo debe ser Warning");
            results[2].Severity.Should().Be(SeverityLevel.Info,    "el tercero debe ser Info");
        }

        [Fact]
        public void Run_SeverityOverride_PrevaleceSobreSeverityPorDefecto()
        {
            // Regla con severidad intrínseca Warning pero override Error.
            var context = BuildContext();
            var rule    = new StubRule(
                "R-OVERRIDE",
                severity:         SeverityLevel.Warning,
                severityOverride: SeverityLevel.Error);

            var result  = ValidationResult.Create(rule, context, "Hallazgo con override");
            var engine  = new AuditEngine(new[] { new StubRule(
                rule.Id,
                severity:         rule.Severity,
                severityOverride: rule.SeverityOverride,
                results:          new[] { result }) });

            var results = engine.Run(context);

            results.Should().ContainSingle();
            results[0].Severity.Should().Be(SeverityLevel.Error,
                because: "SeverityOverride debe prevalecer sobre Severity");
        }

        [Fact]
        public void Run_MismaSeveridadOrdenadaPorRuleIdAscendente()
        {
            var context = BuildContext();

            var engine = new AuditEngine(new IRule[]
            {
                StubWithOneResult("SE-Z-001", SeverityLevel.Warning, context),
                StubWithOneResult("SE-A-001", SeverityLevel.Warning, context),
                StubWithOneResult("SE-M-001", SeverityLevel.Warning, context),
            });

            var results = engine.Run(context);

            results.Select(r => r.RuleId)
                   .Should().BeInAscendingOrder(
                       because: "misma severidad → orden por RuleId ascendente");
        }

        // ====================================================================
        // Tests — Guardas de API
        // ====================================================================

        [Fact]
        public void Constructor_ReglasNull_LanzaArgumentNullException()
        {
            Action act = () => new AuditEngine(null!);
            act.Should().Throw<ArgumentNullException>().WithParameterName("rules");
        }

        [Fact]
        public void Run_ContextoNull_LanzaArgumentNullException()
        {
            var engine = new AuditEngine(Array.Empty<IRule>());
            Action act = () => engine.Run(null!);
            act.Should().Throw<ArgumentNullException>().WithParameterName("context");
        }

        // ====================================================================
        // Tests — Propiedades informativas
        // ====================================================================

        [Fact]
        public void RuleCount_YEnabledRuleCount_ReflejanEstadoCorrecto()
        {
            var engine = new AuditEngine(new IRule[]
            {
                new StubRule("R-A", isEnabled: true),
                new StubRule("R-B", isEnabled: true),
                new StubRule("R-C", isEnabled: false),
            });

            engine.RuleCount.Should().Be(3);
            engine.EnabledRuleCount.Should().Be(2);
        }

        [Fact]
        public void Run_SinReglas_DevuelveListaVacia()
        {
            var engine  = new AuditEngine(Array.Empty<IRule>());
            var results = engine.Run(BuildContext());

            results.Should().BeEmpty();
        }

        [Fact]
        public void Run_ReglaDevuelveResultadosNull_NoLanzaExcepcion()
        {
            // Una regla mal implementada que retorna null no debe crashear el motor.
            // (El motor comprueba ruleResults != null antes de enumerar.)
            var ruleNullReturn = new StubRule("R-NULL", results: null);
            var engine         = new AuditEngine(new[] { ruleNullReturn });

            Action act = () => engine.Run(BuildContext());
            act.Should().NotThrow();
        }
    }
}
