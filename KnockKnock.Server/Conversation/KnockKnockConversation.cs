using KnockKnock.Server.Conversation.Interfaces;
using KnockKnock.Server.Jokes;

namespace KnockKnock.Server.Conversation
{
    /// <summary>
    /// The rules of the Knock Knock protocol for one client. The class knows nothing about TCP.
    /// Each client gets its own object, so the state is never shared between threads.
    /// </summary>
    public sealed class KnockKnockConversation : IConversation
    {
        private const string Opening = "Knock! Knock!";
        private const string WhosThere = "Who's there?";

        private readonly KnockKnockJoke _joke;
        private ConversationState _state;

        public KnockKnockConversation(KnockKnockJoke joke)
        {
            _joke = joke;
            _state = ConversationState.WaitingForWhosThere;
        }

        public ConversationState State
        {
            get { return _state; }
        }

        public bool IsFinished
        {
            get { return _state == ConversationState.Finished; }
        }

        public string Start()
        {
            return Opening;
        }

        public string HandleMessage(string message)
        {
            switch (_state)
            {
                case ConversationState.WaitingForWhosThere:
                    if (IsMatch(message, WhosThere))
                    {
                        _state = ConversationState.WaitingForWho;
                        return _joke.Who;
                    }
                    // Wrong reply: the state does not change, and the server repeats its line.
                    return $"You're supposed to say \"{WhosThere}\"! Try again. {Opening}";

                case ConversationState.WaitingForWho:
                    string expected = $"{_joke.Who} who?";
                    if (IsMatch(message, expected))
                    {
                        _state = ConversationState.Finished;
                        return _joke.Punchline;
                    }
                    // Wrong reply: the state does not change, and the server repeats the name.
                    return $"You're supposed to say \"{expected}\"! Try again. {_joke.Who}";

                default:
                    return "The joke is over. Bye!";
            }
        }

        /// <summary>
        /// Compares ignoring case, leading/trailing whitespace and "curly" apostrophes.
        /// </summary>
        private static bool IsMatch(string actual, string expected)
        {
            string normalized = actual.Trim().Replace('’', '\'');
            return string.Equals(normalized, expected, StringComparison.OrdinalIgnoreCase);
        }
    }
}
