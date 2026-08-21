// =============================================================================
// SE_CadLinter.Core — Enums/TargetEntity.cs
// =============================================================================
// Tipos de documento de Solid Edge que puede auditar una regla.
//
// Se declara como [Flags] para dos propósitos clave:
//   1. Una regla puede aplicar a varios tipos sin duplicar código:
//      ej. Target = Part | SheetMetal (ambos comparten la misma lógica geométrica).
//   2. El motor filtra reglas con una sola operación bit a bit (context & rule != 0),
//      evitando if/switch acoplados a tipos concretos.
// =============================================================================

using System;

namespace SE_CadLinter.Core.Enums
{
    /// <summary>
    /// Tipos de documento de Solid Edge a los que puede aplicar una regla.
    /// Los valores son potencias de 2 para que las combinaciones con '|' sean
    /// inequívocas y la comparación con '&amp;' sea correcta.
    /// </summary>
    [Flags]
    public enum TargetEntity
    {
        /// <summary>Sin objetivo definido. No debe usarse en reglas reales.</summary>
        None = 0,

        /// <summary>Documento de pieza sólida (extensión <c>.par</c>).</summary>
        Part = 1 << 0,       // 1

        /// <summary>Documento de ensamblaje (extensión <c>.asm</c>).</summary>
        Assembly = 1 << 1,   // 2

        /// <summary>Documento de chapa metálica (extensión <c>.psm</c>).</summary>
        SheetMetal = 1 << 2, // 4

        /// <summary>Documento de plano 2D (extensión <c>.dft</c>).</summary>
        Draft = 1 << 3,      // 8

        /// <summary>
        /// Combinación de todos los tipos. Útil para reglas transversales
        /// (ej. auditoría de metadatos que aplica a cualquier documento).
        /// </summary>
        All = Part | Assembly | SheetMetal | Draft
    }
}
