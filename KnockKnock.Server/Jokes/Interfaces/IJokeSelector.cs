namespace KnockKnock.Server.Jokes.Interfaces
{
    /// <summary>
    /// Strategy Pattern: common interface for all ways of picking a joke.
    /// Implementations are singletons and are called from several threads, so they must be thread-safe.
    /// </summary>
    public interface IJokeSelector
    {
        KnockKnockJoke SelectJoke();
    }
}
