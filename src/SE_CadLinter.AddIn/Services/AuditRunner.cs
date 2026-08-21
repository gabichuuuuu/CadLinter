// =============================================================================
// SE_CadLinter.AddIn — Services/AuditRunner.cs
// =============================================================================
// Fachada que expone la ejecución de auditorías al add-in.
//
// Aísla al add-in de los detalles del motor y facilita el logging de la
// operación completa.
// =============================================================================

using System.Collections.Generic;
using SE_CadLinter.Core.Engine;
using SE_CadLinter.Core.Models;
using Microsoft.Extensions.Logging;

namespace SE_CadLinter.AddIn.Services
{
    /// <summary>
    /// Servicio que ejecuta auditorías sobre un <see cref="AuditContext"/>.
    /// </summary>
    public sealed class AuditRunner
    {
        private readonly AuditEngine _engine;
        private readonly ILogger<AuditRunner> _logger;

        /// <summary>
        /// Inicializa un nuevo <see cref="AuditRunner"/>.
        /// </summary>
        /// <param name="engine">Motor de auditoría configurado.</param>
        /// <param name="logger">Logger opcional.</param>
        public AuditRunner(AuditEngine engine, ILogger<AuditRunner>? logger = null)
        {
            _engine = engine ?? throw new System.ArgumentNullException(nameof(engine));
            _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditRunner>.Instance;
        }

        /// <summary>
        /// Ejecuta la auditoría sobre el contexto proporcionado y devuelve los
        /// hallazgos encontrados.
        /// </summary>
        /// <param name="context">Contexto con el documento activo de Solid Edge.</param>
        /// <returns>Lista de hallazgos ordenada por severidad.</returns>
        public IReadOnlyList<ValidationResult> Run(AuditContext context)
        {
            _logger.LogInformation("Iniciando auditoría desde el add-in.");
            var results = _engine.Run(context);
            _logger.LogInformation("Auditoría completada: {Count} hallazgos.", results.Count);
            return results;
        }
    }
}
