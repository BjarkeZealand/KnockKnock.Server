namespace KnockKnock.Server.Options
{
    /// <summary>
    /// Settings from the "JokeSelection" section in appsettings.json.
    /// </summary>
    public sealed class JokeSelectionOptions
    {
        public const string SectionName = "JokeSelection";

        /// <summary>
        /// The name of the strategy that picks jokes, e.g. "Random" or "Sequential".
        /// </summary>
        public string Strategy { get; set; } = string.Empty;
    }
}
