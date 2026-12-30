using System.Net;
using System.Net.Sockets;
using NoTiming.Host.LocalDevelopment;

namespace NoTiming.Tests.Host.LocalDevelopment;

public sealed class LocalMongoTests
{
    [Fact]
    public async Task EnsureRunning_WhenThePortAnswers_ShouldNotStartAContainer()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var starts = 0;
        var mongo = new LocalMongo($"mongodb://127.0.0.1:{port}/nts", () => Started(ref starts));

        await mongo.EnsureRunning();

        Assert.Equal(0, starts);
    }

    [Fact]
    public async Task EnsureRunning_WhenNothingListens_ShouldStartTheContainer()
    {
        var starts = 0;
        var mongo = new LocalMongo(ClosedPortConnectionString(), () => Started(ref starts));

        await mongo.EnsureRunning();

        Assert.Equal(1, starts);
    }

    [Fact]
    public async Task EnsureRunning_WhenMongoIsOnAnotherMachine_ShouldNotStartAContainer()
    {
        var starts = 0;
        var mongo = new LocalMongo("mongodb://mongo.example.test/nts", () => Started(ref starts));

        await mongo.EnsureRunning();

        Assert.Equal(0, starts);
    }

    [Fact]
    public async Task EnsureRunning_WhenTheContainerDoesNotStart_ShouldSayToStartDocker()
    {
        var mongo = new LocalMongo(ClosedPortConnectionString(), () => Task.FromResult(false));

        var exception = await Assert.ThrowsAsync<ApplicationException>(mongo.EnsureRunning);

        Assert.Contains("Start Docker Desktop", exception.Message);
    }

    static Task<bool> Started(ref int starts)
    {
        starts++;
        return Task.FromResult(true);
    }

    static string ClosedPortConnectionString()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return $"mongodb://127.0.0.1:{port}/nts";
    }
}
