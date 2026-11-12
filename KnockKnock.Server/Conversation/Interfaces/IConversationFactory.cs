namespace KnockKnock.Server.Conversation.Interfaces
{
    /// <summary>
    /// Creates a new, independent conversation for each client.
    /// </summary>
    public interface IConversationFactory
    {
        IConversation Create();
    }
}
