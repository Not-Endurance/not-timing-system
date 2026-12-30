using System.Net;
using NoTiming.Judge.Features.Startup;

namespace NoTiming.Judge.Tests.Features.Startup;

public sealed class ServerReadinessTests
{
    static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
    static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task WaitUntilReady_WhenServerAnswers_ShouldReturnTrue()
    {
        var server = new FakeServer(() => new HttpResponseMessage(HttpStatusCode.OK));

        var ready = await Readiness(server).WaitUntilReady("http://localhost:11337", Long);

        Assert.True(ready);
        Assert.Equal("http://localhost:11337/healthz", server.LastAddress);
    }

    [Fact]
    public async Task WaitUntilReady_WhenServerIsStillStarting_ShouldTryAgain()
    {
        var server = new FakeServer(
            () => throw new HttpRequestException("Connection refused"),
            () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            () => new HttpResponseMessage(HttpStatusCode.OK)
        );

        var ready = await Readiness(server).WaitUntilReady("http://localhost:11337", Long);

        Assert.True(ready);
        Assert.Equal(3, server.Requests);
    }

    [Fact]
    public async Task WaitUntilReady_WhenServerNeverAnswers_ShouldReturnFalse()
    {
        var server = new FakeServer(() => throw new HttpRequestException("Connection refused"));

        var ready = await Readiness(server).WaitUntilReady("http://localhost:11337", Short);

        Assert.False(ready);
    }

    static ServerReadiness Readiness(FakeServer server)
    {
        return new ServerReadiness(new HttpClient(server), TimeSpan.FromMilliseconds(1));
    }

    // Gives each answer once, in order, and then repeats the last one.
    sealed class FakeServer : HttpMessageHandler
    {
        readonly Func<HttpResponseMessage>[] _answers;

        public FakeServer(params Func<HttpResponseMessage>[] answers)
        {
            _answers = answers;
        }

        public int Requests { get; private set; }
        public string? LastAddress { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            LastAddress = request.RequestUri?.AbsoluteUri;
            var answer = _answers[Math.Min(Requests, _answers.Length - 1)];
            Requests++;
            return Task.FromResult(answer());
        }
    }
}
