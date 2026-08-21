// =============================================================================
// SE_CadLinter.Core — Composition/ServiceCollectionExtensions.cs
// =============================================================================
// Punto de entrada para registrar el CAD Linter en un contenedor de DI.
//
// Patrón de uso:
//
//   // En el bootstrap de la aplicación (add-in, host de consola, etc.):
//   services
//       .AddSE_CadLinter(configuration)
//       .AddRule<MassCheckRule, MassCheckSettings>("SE-MASS-001", configuration)
//       .AddRule<MetadataRule,  MetadataSettings> ("SE-META-001", configuration)
//       .AddRule<PropCheckRule>                   ("SE-PROP-001", configuration);
//
//   // Resolver el motor (IEnumerable<IRule> se resuelve automáticamente):
//   var engine = provider.GetRequiredService<AuditEngine>();
//
// Beneficio clave: añadir una regla nueva = una llamada a AddRule<>().
// El motor (AuditEngine) y los demás servicios no se modifican.
// =============================================================================

using System;
using SE_CadLinter.Core.Abstractions;
using SE_CadLinter.Core.Configuration;
using SE_CadLinter.Core.Engine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SE_CadLinter.Core.Composition
{
    /// <summary>
    /// Métodos de extensión para registrar los servicios del CAD Linter en
    /// un <see cref="IServiceCollection"/>.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        // ------------------------------------------------------------------ Registro principal

        /// <summary>
        /// Registra el motor <see cref="AuditEngine"/> y la configuración raíz
        /// del CAD Linter.
        /// </summary>
        /// <param name="services">Colección de servicios del contenedor DI.</param>
        /// <param name="configuration">
        /// Configuración de la aplicación. Si es <c>null</c> se omite el binding
        /// de <see cref="AuditConfiguration"/> (útil en tests unitarios).
        /// </param>
        /// <returns>
        /// La misma <paramref name="services"/> para encadenamiento fluido.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Si <paramref name="services"/> es <c>null</c>.
        /// </exception>
        public static IServiceCollection AddSE_CadLinter(
            this IServiceCollection services,
            IConfiguration?         configuration = null)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));

            // AuditEngine resuelve IEnumerable<IRule> automáticamente del contenedor,
            // recogiendo todas las implementaciones registradas con AddRule<>.
            services.AddTransient<AuditEngine>();

            // Bindear la sección raíz de configuración si se proporciona.
            if (configuration != null)
            {
                services.Configure<AuditConfiguration>(
                    configuration.GetSection(AuditConfiguration.SectionKey));
            }

            return services;
        }

        // ------------------------------------------------------------------ Registro de reglas

        /// <summary>
        /// Registra una regla de auditoría junto con su tipo de settings específico,
        /// bindeando la sección de configuración JSON correspondiente.
        /// </summary>
        /// <typeparam name="TRule">
        /// Implementación concreta de <see cref="IRule"/> a registrar.
        /// </typeparam>
        /// <typeparam name="TSettings">
        /// Tipo de settings propio de la regla, subclase de <see cref="RuleSettings"/>.
        /// Se inyectará en el constructor de <typeparamref name="TRule"/> como
        /// <c>IOptions&lt;TSettings&gt;</c>.
        /// </typeparam>
        /// <param name="services">Colección de servicios.</param>
        /// <param name="ruleId">
        /// <see cref="IRule.Id"/> de la regla, que actúa como clave de sección en
        /// el JSON (ej. <c>"SE-META-001"</c>).
        /// Si es <c>null</c> o vacío, no se intenta bindear la configuración.
        /// </param>
        /// <param name="configuration">
        /// Configuración de la aplicación. Necesaria para bindear la sección.
        /// Puede ser <c>null</c> en tests sin configuración externa.
        /// </param>
        /// <returns>La misma <paramref name="services"/> para encadenamiento fluido.</returns>
        /// <exception cref="ArgumentNullException">Si <paramref name="services"/> es <c>null</c>.</exception>
        public static IServiceCollection AddRule<TRule, TSettings>(
            this IServiceCollection services,
            string                  ruleId,
            IConfiguration?         configuration = null)
            where TRule     : class, IRule
            where TSettings : RuleSettings
        {
            if (services == null) throw new ArgumentNullException(nameof(services));

            // Registrar como IRule permite a IEnumerable<IRule> recoger todas las
            // reglas registradas, que el constructor de AuditEngine consume.
            services.AddTransient<IRule, TRule>();

            // Bindear la sección de configuración específica de la regla.
            if (!string.IsNullOrWhiteSpace(ruleId) && configuration != null)
            {
                var ruleSection = configuration
                    .GetSection(AuditConfiguration.SectionKey)
                    .GetSection("Rules")
                    .GetSection(ruleId);

                services.Configure<TSettings>(ruleSection);
            }

            return services;
        }

        /// <summary>
        /// Sobrecarga para reglas que no requieren settings personalizados y
        /// utilizan directamente la clase base <see cref="RuleSettings"/>.
        /// </summary>
        /// <typeparam name="TRule">Implementación de <see cref="IRule"/>.</typeparam>
        /// <param name="services">Colección de servicios.</param>
        /// <param name="ruleId">Id de la regla (clave de sección JSON).</param>
        /// <param name="configuration">Configuración de la aplicación.</param>
        /// <returns>La misma <paramref name="services"/> para encadenamiento fluido.</returns>
        public static IServiceCollection AddRule<TRule>(
            this IServiceCollection services,
            string                  ruleId,
            IConfiguration?         configuration = null)
            where TRule : class, IRule
            => services.AddRule<TRule, RuleSettings>(ruleId, configuration);
    }
}
