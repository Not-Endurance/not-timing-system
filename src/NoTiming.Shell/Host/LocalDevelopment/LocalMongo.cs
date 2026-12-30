using System.Net.Sockets;
using MongoDB.Driver;

namespace NoTiming.Host.LocalDevelopment;

// Makes sure MongoDB runs before a local Shell connects to it. Without it the Shell fails only after a 30 second timeout.
internal sealed class LocalMongo
{
    static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);

    readonly string _connectionString;
    readonly Func<Task<bool>> _startContainer;

    public LocalMongo(string connectionString, Func<Task<bool>> startContainer)
    {
        _connectionString = connectionString;
        _startContainer = startContainer;
    }

    public async Task EnsureRunning()
    {
        if (await IsListening())
        {
            return;
        }

        Console.WriteLine("MongoDB is not running. Starting it with Docker...");
        if (!await _startContainer())
        {
            throw new ApplicationException(
                "MongoDB is not running and Docker could not start it. Start Docker Desktop, then start NoTiming again."
            );
        }
    }

    async Task<bool> IsListening()
    {
        var server = MongoUrl.Create(_connectionString).Server;
        using var client = new TcpClient();
        using var timeout = new CancellationTokenSource(ConnectTimeout);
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
