using KnockKnock.Server.Jokes;

namespace KnockKnock.Server.Options
{
    /// <summary>
    /// The "Jokes" list from appsettings.json.
    /// </summary>
    public sealed class JokeCatalogOptions
    {
        public List<KnockKnockJoke> Jokes { get; set; } = new List<KnockKnockJoke>();
    }
}
