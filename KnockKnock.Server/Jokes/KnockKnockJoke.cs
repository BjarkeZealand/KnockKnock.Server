namespace KnockKnock.Server.Jokes
{
    /// <summary>
    /// One joke. The objects are created at startup from the configuration and never changed afterwards,
    /// so they can be shared freely between the client threads.
    /// </summary>
    public sealed class KnockKnockJoke
    {
        public string Who { get; set; } = string.Empty;
        public string Punchline { get; set; } = string.Empty;
    }
}
