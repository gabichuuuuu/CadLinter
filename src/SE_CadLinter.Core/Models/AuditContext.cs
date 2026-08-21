// =============================================================================
// SE_CadLinter.Core — Models/AuditContext.cs
// =============================================================================
// Encapsula TODA la información disponible durante una sesión de auditoría.
//
// Diseño deliberado:
//   • Application y Document se exponen como 'object' para que SE_CadLinter.Core
//     no dependa de la interop COM de Solid Edge. El proyecto SE_CadLinter.Rules
//     (que SÍ referencia SolidEdgeFramework) realiza el casteo al tipo concreto.
//   • DocumentType se resuelve UNA SOLA VEZ por quien construye el contexto;
//     el motor y las reglas lo consumen sin recalcularlo.
//   • Logger nunca es null: si no se inyecta uno se sustituye por NullLogger,
//     evitando null-checks en toda la capa de reglas.
// =============================================================================

using System;
using SE_CadLinter.Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace SE_CadLinter.Core.Models
{
    /// <summary>
    /// Contexto inmutable que agrupa el documento activo de Solid Edge con sus
    /// metadatos y la infraestructura de logging, listo para ser consumido por
    /// el motor y por cada regla de auditoría.
    /// </summary>
    public sealed class AuditContext
    {
        // ------------------------------------------------------------------ Constructor

        /// <summary>
        /// Inicializa un nuevo <see cref="AuditContext"/>.
        /// </summary>
        /// <param name="application">
        /// Instancia de <c>SolidEdgeFramework.Application</c> tipada como <c>object</c>
        /// para desacoplar el Core de la interop COM.
        /// Puede ser <c>null</c> en entornos de test donde no existe una sesión real.
        /// </param>
        /// <param name="document">
        /// Documento activo de Solid Edge (<c>PartDocument</c>, <c>AssemblyDocument</c>,
        /// etc.) tipado como <c>object</c>. Las reglas concretas realizan el casteo
        /// al tipo COM que necesiten.
        /// Puede ser <c>null</c> en entornos de test.
        /// </param>
        /// <param name="documentType">
        /// Tipo de documento pre-resuelto. El motor lo usa para filtrar reglas sin
        /// ejecutarlas; las reglas pueden usarlo para branching interno.
        /// </param>
        /// <param name="documentName">
        /// Nombre del archivo sin extensión (ej. "Pieza_001").
        /// </param>
        /// <param name="documentPath">
        /// Ruta completa al archivo en disco (ej. "C:\Proyecto\Pieza_001.par").
        /// </param>
        /// <param name="logger">
        /// Logger opcional. Si es <c>null</c> se usa <see cref="NullLogger.Instance"/>
        /// para evitar null-checks en toda la capa de reglas.
        /// </param>
        public AuditContext(
            object       application,
            object       document,
            TargetEntity documentType,
            string       documentName,
            string       documentPath,
            ILogger?     logger = null)
        {
            Application  = application;
            Document     = document;
            DocumentType = documentType;
            DocumentName = documentName ?? string.Empty;
            DocumentPath = documentPath ?? string.Empty;
            Logger       = logger ?? NullLogger.Instance;
        }

        // ------------------------------------------------------------------ Propiedades

        /// <summary>
        /// Instancia de <c>SolidEdgeFramework.Application</c>.
        /// Castear al tipo COM requerido en cada regla concreta.
        /// Puede ser <c>null</c> en tests.
        /// </summary>
        public object Application { get; }

        /// <summary>
        /// Documento activo de Solid Edge.
        /// Castear en la regla concreta al tipo COM correspondiente
        /// (p.ej. <c>(SolidEdgePart.PartDocument)context.Document</c>).
        /// Puede ser <c>null</c> en tests.
        /// </summary>
        public object Document { get; }

        /// <summary>
        /// Tipo de documento de Solid Edge, resuelto una única vez al crear el contexto.
        /// El motor lo compara con <see cref="Abstractions.IRule.Target"/> usando
        /// <see cref="Matches"/> antes de ejecutar cada regla.
        /// </summary>
        public TargetEntity DocumentType { get; }

        /// <summary>Nombre del archivo del documento sin extensión.</summary>
        public string DocumentName { get; }

        /// <summary>Ruta completa al archivo del documento en disco.</summary>
        public string DocumentPath { get; }

        /// <summary>
        /// Logger disponible para las reglas. Nunca es <c>null</c>.
        /// </summary>
        public ILogger Logger { get; }

        // ------------------------------------------------------------------ Helpers

        /// <summary>
        /// Determina si el tipo de documento de este contexto está cubierto por el
        /// objetivo de una regla candidata.
        /// </summary>
        /// <param name="ruleTarget">
        /// Valor de <see cref="Abstractions.IRule.Target"/> de la regla.
        /// </param>
        /// <returns>
        /// <c>true</c> si hay al menos un bit en común; <c>false</c> en caso contrario.
        /// </returns>
        /// <example>
        /// Contexto con <c>DocumentType = Part</c>:
        /// <list type="bullet">
        ///   <item><c>Matches(Part)</c> → <c>true</c></item>
        ///   <item><c>Matches(Part | Assembly)</c> → <c>true</c></item>
        ///   <item><c>Matches(Assembly)</c> → <c>false</c></item>
        ///   <item><c>Matches(All)</c> → <c>true</c></item>
        /// </list>
        /// </example>
        public bool Matches(TargetEntity ruleTarget)
            => (DocumentType & ruleTarget) != TargetEntity.None;

        /// <inheritdoc/>
        public override string ToString()
            => $"[{DocumentType}] {DocumentName} — {DocumentPath}";
    }
}
