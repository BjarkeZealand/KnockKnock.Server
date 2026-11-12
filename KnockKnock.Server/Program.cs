using System.Net.Sockets;
using KnockKnock.Server.Conversation;
using KnockKnock.Server.Conversation.Interfaces;
using KnockKnock.Server.Jokes;
using KnockKnock.Server.Networking;
using KnockKnock.Server.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace KnockKnock.Server
{
    /// <summary>
    /// Composition root: the only place where concrete classes are wired together.
    /// </summary>
    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                // Loads appsettings.json automatically and sets up DI + logging.
                HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

                ConfigureOptions(builder);
                ConfigureServices(builder.Services);

                using IHost host = builder.Build();

                // Start() runs the validation (ValidateOnStart) and enables Ctrl+C handling.
                host.Start();

                KnockKnockServer server = host.Services.GetRequiredService<KnockKnockServer>();
                IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

                // The main thread listens for connections until Ctrl+C is pressed.
                server.Run(lifetime.ApplicationStopping);

                host.StopAsync().GetAwaiter().GetResult();
            }
            catch (OptionsValidationException ex)
            {
                Console.Error.WriteLine("Konfigurationen i appsettings.json er ugyldig:");
                foreach (string failure in ex.Failures)
                {
                    Console.Error.WriteLine($"  - {failure}");
                }
                Environment.ExitCode = 1;
            }
            catch (SocketException ex)
            {
                Console.Error.WriteLine($"Serveren kunne ikke åbne porten (er den allerede i brug?): {ex.Message}");
                Environment.ExitCode = 1;
            }
            catch (Exception ex)
            {
                // E.g. a syntax error in the JSON file, or text where a number is expected.
                Console.Error.WriteLine($"Serveren kunne ikke starte. Tjek appsettings.json: {ex.Message}");
                Environment.ExitCode = 1;
            }
        }

        /// <summary>
        /// Options Pattern: the configuration is bound to strongly typed classes and validated at startup.
        /// </summary>
        private static void ConfigureOptions(HostApplicationBuilder builder)
        {
            builder.Services.AddOptions<ServerOptions>()
                .Bind(builder.Configuration.GetSection(ServerOptions.SectionName))
                .Validate(o => o.Port >= 1 && o.Port <= 65535,
                    "Server:Port skal være et tal mellem 1 og 65535.")
                .Validate(o => o.MaxClients >= 1,
                    "Server:MaxClients skal være mindst 1.")
                .ValidateOnStart();

            builder.Services.AddOptions<JokeSelectionOptions>()
                .Bind(builder.Configuration.GetSection(JokeSelectionOptions.SectionName))
                .Validate(o => JokeSelectionStrategies.IsKnown(o.Strategy),
                    $"JokeSelection:Strategy er ugyldig. Gyldige værdier: {JokeSelectionStrategies.KnownNames}.")
                .ValidateOnStart();

            // "Jokes" sits at the root of the file, so JokeCatalogOptions is bound to the whole configuration.
            builder.Services.AddOptions<JokeCatalogOptions>()
                .Bind(builder.Configuration)
                .Validate(o => o.Jokes.Count >= 1,
                    "Jokes skal indeholde mindst én vittighed.")
                .Validate(o => o.Jokes.All(j => j != null
                                                && !string.IsNullOrWhiteSpace(j.Who)
                                                && !string.IsNullOrWhiteSpace(j.Punchline)),
                    "Alle vittigheder i Jokes skal have både 'Who' og 'Punchline' udfyldt.")
                .ValidateOnStart();
        }

        /// <summary>
        /// Dependency Injection: all services are singletons because they are shared by all client threads.
        /// </summary>
        private static void ConfigureServices(IServiceCollection services)
        {
            JokeSelectionStrategies.AddJokeSelection(services);   // IJokeSelector (Strategy Pattern)
            services.AddSingleton<IConversationFactory, KnockKnockConversationFactory>();
            services.AddSingleton<KnockKnockServer>();
        }
    }
}
