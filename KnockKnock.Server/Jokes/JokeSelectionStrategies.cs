using KnockKnock.Server.Jokes.Interfaces;
using KnockKnock.Server.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace KnockKnock.Server.Jokes
{
    /// <summary>
    /// Maps the strategy name in the configuration to a concrete IJokeSelector.
    /// A new strategy is added by writing a new class and adding one line to the table below -
    /// neither the conversation logic nor the network code has to change.
    /// </summary>
    public static class JokeSelectionStrategies
    {
        private static readonly Dictionary<string, Type> Strategies =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
            {
                { "Random", typeof(RandomJokeSelector) },
                { "Sequential", typeof(SequentialJokeSelector) }
            };

        public static string KnownNames
        {
            get { return string.Join(", ", Strategies.Keys); }
        }

        public static bool IsKnown(string? name)
        {
            return name != null && Strategies.ContainsKey(name);
        }

        public static void AddJokeSelection(IServiceCollection services)
        {
            // Singleton: all clients share the same selector (required so that
            // Sequential can remember how far it has got).
            services.AddSingleton<IJokeSelector>(provider =>
            {
                JokeSelectionOptions options = provider.GetRequiredService<IOptions<JokeSelectionOptions>>().Value;
                Type strategyType = Strategies[options.Strategy];
                return (IJokeSelector)ActivatorUtilities.CreateInstance(provider, strategyType);
            });
        }
    }
}
