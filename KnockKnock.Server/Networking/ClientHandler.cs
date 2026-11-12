using System.Net.Sockets;
using System.Text;
using KnockKnock.Server.Conversation.Interfaces;

namespace KnockKnock.Server.Networking
{
    /// <summary>
    /// Handles the TCP communication with one client: reads a line, passes it to the conversation
    /// and sends the reply back. Protocol: one UTF-8 encoded message per line.
    /// </summary>
    public sealed class ClientHandler
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private readonly TcpClient _client;
        private readonly IConversation _conversation;

        public ClientHandler(TcpClient client, IConversation conversation)
        {
            _client = client;
            _conversation = conversation;
        }

        /// <summary>
        /// Runs the conversation. Returns true if it was completed, and false
        /// if the client closed the connection along the way.
        /// </summary>
        public bool Run()
        {
            using (NetworkStream stream = _client.GetStream())
            using (StreamReader reader = new StreamReader(stream, Utf8NoBom))
            using (StreamWriter writer = new StreamWriter(stream, Utf8NoBom))
            {
                writer.AutoFlush = true;
                writer.NewLine = "\n";

                writer.WriteLine(_conversation.Start());

                while (!_conversation.IsFinished)
                {
                    string? message = reader.ReadLine();
                    if (message == null)
                    {
                        // The client has closed the connection.
                        return false;
                    }

                    writer.WriteLine(_conversation.HandleMessage(message));
                }

                return true;
            }
        }
    }
}
