namespace KnockKnock.Server.Conversation.Interfaces
{
    /// <summary>
    /// One client's conversation. The network code only knows this interface and therefore
    /// knows nothing about the Knock Knock rules.
    /// </summary>
    public interface IConversation
    {
        /// <summary>
        /// True when the conversation is over and the connection can be closed.
        /// </summary>
        bool IsFinished { get; }

        /// <summary>
        /// The server's first message.
        /// </summary>
        string Start();

        /// <summary>
        /// Handles a message from the client and returns the server's reply.
        /// </summary>
        string HandleMessage(string message);
    }
}
