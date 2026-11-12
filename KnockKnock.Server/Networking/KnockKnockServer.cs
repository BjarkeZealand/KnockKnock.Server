using System.Net;
using System.Net.Sockets;
using System.Text;
using KnockKnock.Server.Conversation.Interfaces;
using KnockKnock.Server.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnockKnock.Server.Networking
{
    /// <summary>
    /// Accepts TCP connections and starts one thread per client.
    /// Knows neither jokes nor conversation rules - only IConversationFactory.
    /// </summary>
    public sealed class KnockKnockServer
    {
        private readonly ServerOptions _options;
        private readonly IConversationFactory _conversationFactory;
        private readonly ILogger<KnockKnockServer> _logger;

        // Shared between the main thread and all client threads -> all access happens under _lock.
        private readonly object _lock = new object();
        private readonly Dictionary<int, ClientSession> _sessions = new Dictionary<int, ClientSession>();
        private int _nextClientId;

        public KnockKnockServer(
            IOptions<ServerOptions> options,
            IConversationFactory conversationFactory,
            ILogger<KnockKnockServer> logger)
        {
            _options = options.Value;
            _conversationFactory = conversationFactory;
            _logger = logger;
        }

        /// <summary>
        /// Listens on the calling thread (the main thread) until stoppingToken is cancelled.
        /// </summary>
        public void Run(CancellationToken stoppingToken)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, _options.Port);
            listener.Start();

            // AcceptTcpClient() blocks. When the server has to stop, the listener is closed,
            // which makes AcceptTcpClient() throw an exception so the loop can end.
            using (stoppingToken.Register(listener.Stop))
            {
                _logger.LogInformation(
                    "Serveren lytter på port {Port} (maks. {MaxClients} samtidige klienter). Tryk Ctrl+C for at stoppe.",
                    _options.Port, _options.MaxClients);

                try
                {
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        TcpClient client;
                        try
                        {
                            client = listener.AcceptTcpClient();
                        }
                        catch (SocketException) when (stoppingToken.IsCancellationRequested)
                        {
                            // Expected during shutdown.
                            break;
                        }
                        catch (InvalidOperationException) when (stoppingToken.IsCancellationRequested)
                        {
                            // Expected during shutdown (also covers ObjectDisposedException).
                            break;
                        }

                        HandleNewConnection(client);
                    }
                }
                finally
                {
                    listener.Stop();
                    Shutdown();
                }
            }
        }

        private void HandleNewConnection(TcpClient client)
        {
            Thread? thread = null;
            int clientId = 0;

            // The count check and the add happen inside the same lock, so two connections
            // cannot both take the last free slot.
            lock (_lock)
            {
                if (_sessions.Count < _options.MaxClients)
                {
                    _nextClientId++;
                    clientId = _nextClientId;

                    int id = clientId;
                    thread = new Thread(() => ServeClient(id, client));
                    thread.IsBackground = true;
                    thread.Name = $"Client-{id}";

                    _sessions.Add(id, new ClientSession(client, thread));
                }
            }

            if (thread == null)
            {
                Reject(client);
                return;
            }

            _logger.LogInformation("Klient {ClientId} forbundet fra {Endpoint}.", clientId, client.Client.RemoteEndPoint);
            thread.Start();
        }

        /// <summary>
        /// Runs on the client's own thread.
        /// </summary>
        private void ServeClient(int clientId, TcpClient client)
        {
            try
            {
                IConversation conversation = _conversationFactory.Create();
                ClientHandler handler = new ClientHandler(client, conversation);

                bool completed = handler.Run();

                if (completed)
                {
                    _logger.LogInformation("Klient {ClientId} har gennemført sin samtale.", clientId);
                }
                else
                {
                    _logger.LogInformation("Klient {ClientId} afbrød forbindelsen.", clientId);
                }
            }
            catch (IOException)
            {
                // The client disappeared, or the server is shutting down. Only affects this thread.
                _logger.LogInformation("Forbindelsen til klient {ClientId} blev afbrudt.", clientId);
            }
            catch (SocketException)
            {
                _logger.LogInformation("Forbindelsen til klient {ClientId} blev afbrudt.", clientId);
            }
            catch (ObjectDisposedException)
            {
                _logger.LogInformation("Forbindelsen til klient {ClientId} blev afbrudt.", clientId);
            }
            catch (Exception ex)
            {
                // An unexpected error for one client must not bring down the whole server.
                _logger.LogError(ex, "Uventet fejl hos klient {ClientId}.", clientId);
            }
            finally
            {
                client.Dispose();
                lock (_lock)
                {
                    _sessions.Remove(clientId);
                }
            }
        }

        /// <summary>
        /// Politely rejects a client when the server is full.
        /// </summary>
        private void Reject(TcpClient client)
        {
            _logger.LogWarning(
                "Maks. antal klienter ({MaxClients}) er nået - en ny forbindelse blev afvist.",
                _options.MaxClients);

            try
            {
                client.SendTimeout = 2000;
                byte[] message = Encoding.UTF8.GetBytes("Sorry, the server is full. Please try again later.\n");
                client.GetStream().Write(message, 0, message.Length);
            }
            catch (IOException)
            {
                // The client already disappeared - nothing to do.
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                client.Dispose();
            }
        }

        /// <summary>
        /// Closes all open connections and waits for the client threads to finish.
        /// </summary>
        private void Shutdown()
        {
            List<ClientSession> sessions;
            lock (_lock)
            {
                sessions = new List<ClientSession>(_sessions.Values);
            }

            _logger.LogInformation("Serveren lukker ned. Afslutter {Count} aktive forbindelse(r)...", sessions.Count);

            // Closing the connection interrupts the client thread's blocking ReadLine().
            foreach (ClientSession session in sessions)
            {
                session.Client.Close();
            }

            foreach (ClientSession session in sessions)
            {
                session.Thread.Join(TimeSpan.FromSeconds(2));
            }

            _logger.LogInformation("Serveren er stoppet.");
        }
    }
}
