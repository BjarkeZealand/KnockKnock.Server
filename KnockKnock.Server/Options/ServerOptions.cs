namespace KnockKnock.Server.Options
{
    /// <summary>
    /// Settings from the "Server" section in appsettings.json.
    /// </summary>
    public sealed class ServerOptions
    {
        public const string SectionName = "Server";

        public int Port { get; set; }
        public int MaxClients { get; set; }
    }
}
