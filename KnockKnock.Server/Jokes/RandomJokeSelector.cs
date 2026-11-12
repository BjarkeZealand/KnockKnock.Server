using KnockKnock.Server.Jokes.Interfaces;
using KnockKnock.Server.Options;
using Microsoft.Extensions.Options;

namespace KnockKnock.Server.Jokes
{
    /// <summary>
    /// Picks a random joke.
    /// </summary>
    public sealed class RandomJokeSelector : IJokeSelector
    {
        private readonly IReadOnlyList<KnockKnockJoke> _jokes;

        public RandomJokeSelector(IOptions<JokeCatalogOptions> options)
        {
            _jokes = options.Value.Jokes;
        }

        public KnockKnockJoke SelectJoke()
        {
            // Random.Shared is thread-safe (a plain "new Random()" is not),
            // and the list is only read - so no lock is needed here.
            int index = Random.Shared.Next(_jokes.Count);
            return _jokes[index];
        }
    }
}
