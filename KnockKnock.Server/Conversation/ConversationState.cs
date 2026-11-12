namespace KnockKnock.Server.Conversation
{
    /// <summary>
    /// The states of the conversation - the same as in the state diagram.
    /// </summary>
    public enum ConversationState
    {
        /// <summary>
        /// The server has said "Knock! Knock!" and is waiting for "Who's there?".
        /// </summary>
        WaitingForWhosThere,

        /// <summary>
        /// The server has said the name and is waiting for "name who?".
        /// </summary>
        WaitingForWho,

        /// <summary>
        /// The punchline has been delivered, the conversation is over.
        /// </summary>
        Finished
    }
}
