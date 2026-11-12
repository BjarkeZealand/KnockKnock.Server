using System.Net.Sockets;

namespace KnockKnock.Server.Networking
{
    /// <summary>
    /// An active client: the connection and the thread serving it.
    /// Used by the server to count clients and to shut everything down in a controlled way.
    /// </summary>
    public sealed class ClientSession
    {
        private readonly TcpClient _client;
        private readonly Thread _thread;

        public ClientSession(TcpClient client, Thread thread)
        {
            _client = client;
            _thread = thread;
        }

        public TcpClient Client
        {
            get { return _client; }
        }

        public Thread Thread
        {
            get { return _thread; }
        }
    }
}
