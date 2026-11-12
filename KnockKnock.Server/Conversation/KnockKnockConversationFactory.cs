using KnockKnock.Server.Conversation.Interfaces;
using KnockKnock.Server.Jokes;
using KnockKnock.Server.Jokes.Interfaces;

namespace KnockKnock.Server.Conversation
{
    /// <summary>
    /// Creates Knock Knock conversations with a joke picked by the configured strategy.
    /// </summary>
    public sealed class KnockKnockConversationFactory : IConversationFactory
    {
        private readonly IJokeSelector _jokeSelector;

        public KnockKnockConversationFactory(IJokeSelector jokeSelector)
        {
            _jokeSelector = jokeSelector;
        }

        public IConversation Create()
        {
            KnockKnockJoke joke = _jokeSelector.SelectJoke();
            return new KnockKnockConversation(joke);
        }
    }
}
