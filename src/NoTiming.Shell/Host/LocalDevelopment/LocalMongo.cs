using System.Net;
using System.Net.Sockets;
using MongoDB.Driver;

namespace NoTiming.Host.LocalDevelopment;

// Makes sure MongoDB runs before a local Shell connects to it. Without it the Shell fails only after a 30 second timeout.
internal sealed class LocalMongo
{
    // Windows can take two seconds to refuse ::1 before 127.0.0.1 is tried.
    static readonly TimeSpan CONNECT_TIMEOUT = TimeSpan.FromSeconds(6);

    readonly string _connectionString;
    readonly Func<Task<bool>> _startContainer;

    public LocalMongo(string connectionString, Func<Task<bool>> startContainer)
    {
        _connectionString = connectionString;
        _startContainer = startContainer;
    }

    public async Task EnsureRunning()
    {
        // A connection string to another machine, for example from user secrets, is not for the local container to serve.
        var server = MongoUrl.Create(_connectionString).Server;
        if (!IsLocal(server.Host) || await IsListening(server))
        {
            return;
        }

        Console.WriteLine("MongoDB is not running. Starting it with Docker...");
        if (!await _startContainer())
        {
            throw new ApplicationException(
                "MongoDB is not running and Docker could not start it; any message from Docker is above. "
                    + "Start Docker Desktop if it is not running, then start NoTiming again."
            );
        }
    }

    static bool IsLocal(string host)
    {
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    }

    static async Task<bool> IsListening(MongoServerAddress server)
    {
        using var client = new TcpClient();
        using var timeout = new CancellationTokenSource(CONNECT_TIMEOUT);
        try
        {
            await client.ConnectAsync(server.Host, server.Port, timeout.Token);
            return true;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            return false;
        }
    }
}
