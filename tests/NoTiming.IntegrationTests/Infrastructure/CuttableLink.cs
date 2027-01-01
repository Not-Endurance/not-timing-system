using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace NoTiming.IntegrationTests.Infrastructure;

/// <summary>A relay to NoTiming whose connections can be cut, standing in for a phone that loses its signal.</summary>
internal sealed class CuttableLink : IDisposable
{
    readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    readonly ConcurrentDictionary<TcpClient, byte> _open = new();
    readonly int _targetPort;
    volatile bool _isCut;

    public CuttableLink(int targetPort)
    {
        _targetPort = targetPort;
        _listener.Start();
        _ = Accept();
    }

    public Uri Url => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    public void Cut()
    {
        _isCut = true;
        foreach (var client in _open.Keys)
        {
            client.Close();
        }

        _open.Clear();
    }

    public void Restore()
    {
        _isCut = false;
    }

    public void Dispose()
    {
        Cut();
        _listener.Stop();
    }

    async Task Accept()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync();
                if (_isCut)
                {
                    client.Close();
                    continue;
                }

                _ = Relay(client);
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The listener was stopped.
        }
    }

    async Task Relay(TcpClient client)
    {
        using var target = new TcpClient();
        try
        {
            await target.ConnectAsync(IPAddress.Loopback, _targetPort);
            _open[client] = 0;
            _open[target] = 0;
            await Task.WhenAny(
                client.GetStream().CopyToAsync(target.GetStream()),
                target.GetStream().CopyToAsync(client.GetStream())
            );
        }
        catch (Exception exception)
            when (exception is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // Either end closed the connection, or the link was cut.
        }
        finally
        {
            client.Close();
            _open.TryRemove(client, out _);
            _open.TryRemove(target, out _);
        }
    }
}
