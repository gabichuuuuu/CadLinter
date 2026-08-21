// =============================================================================
// SE_CadLinter.AddIn — Composition/AddInBootstrap.cs
// =============================================================================
// Configura el contenedor de dependencias del add-in.
//
// Responsabilidades:
//   • Cargar rules.config.json desde el directorio del ensamblado.
//   • Registrar SE_CadLinter.Core, la regla demo y cualquier otra regla.
//   • Exponer una fábrica de loggers para diagnóstico.
// =============================================================================

using System;
using System.IO;
using SE_CadLinter.AddIn.Services;
using SE_CadLinter.Core.Composition;
using SE_CadLinter.Core.Engine;
using SE_CadLinter.Rules.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SE_CadLinter.AddIn.Composition
{
    /// <summary>
    /// Bootstrap del add-in: monta la configuración, el contenedor DI y el
    /// <see cref="AuditRunner"/> listo para ejecutar auditorías.
    /// </summary>
    public sealed class AddInBootstrap
    {
        /// <summary>
        /// Inicializa el bootstrap buscando <c>rules.config.json</c> en el
        /// directorio indicado.
        /// </summary>
        /// <param name="baseDirectory">
        /// Directorio donde reside el ensamblado del add-in.
        /// </param>
        public AddInBootstrap(string? baseDirectory)
        {
            BaseDirectory = baseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
        }

        /// <summary>
        /// Directorio base desde el que se carga la configuración.
        /// </summary>
        public string BaseDirectory { get; }

        /// <summary>
        /// Fábrica de loggers configurada por el bootstrap.
        /// </summary>
        public ILoggerFactory LoggerFactory { get; private set; } = Microsoft.Extensions.Logging.LoggerFactory.Create(_ => { });

        /// <summary>
        /// Crea y devuelve un <see cref="AuditRunner"/> configurado.
        /// </summary>
        /// <returns>Runner listo para ejecutar auditorías.</returns>
        public AuditRunner CreateRunner()
        {
            var configPath = Path.Combine(BaseDirectory, "rules.config.json");

            var configuration = new ConfigurationBuilder()
                .SetBasePath(BaseDirectory)
                .AddJsonFile("rules.config.json", optional: false, reloadOnChange: false)
                .Build();

            LoggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
            {
                builder.SetMinimumLevel(LogLevel.Debug);
                builder.AddDebug();
            });

            var services = new ServiceCollection();
            services.AddSingleton(LoggerFactory);
            services.AddLogging();

            services.AddSE_CadLinter(configuration)
                    .AddRule<DemoRule, DemoRuleSettings>("SE-DEMO-001", configuration);

            var provider = services.BuildServiceProvider();
            var engine = provider.GetRequiredService<AuditEngine>();

            return new AuditRunner(engine, LoggerFactory.CreateLogger<AuditRunner>());
        }
    }
}
