using KnockKnock.Server.Jokes.Interfaces;
using KnockKnock.Server.Options;
using Microsoft.Extensions.Options;

namespace KnockKnock.Server.Jokes
{
    /// <summary>
    /// Picks the jokes in order and starts over after the last one.
    /// </summary>
    public sealed class SequentialJokeSelector : IJokeSelector
    {
        private readonly IReadOnlyList<KnockKnockJoke> _jokes;
        private readonly object _lock = new object();
        private int _nextIndex;

        public SequentialJokeSelector(IOptions<JokeCatalogOptions> options)
        {
            _jokes = options.Value.Jokes;
        }

        public KnockKnockJoke SelectJoke()
        {
            // _nextIndex is shared between all client threads. Without the lock, two threads could read
            // the same index at the same time (race condition) and get the same joke.
            lock (_lock)
            {
                KnockKnockJoke joke = _jokes[_nextIndex];
                _nextIndex = (_nextIndex + 1) % _jokes.Count;
                return joke;
            }
        }
    }
}
