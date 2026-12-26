using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NC.Application.HTTP;
using NC.Application.Identity;
using NC.Application.RPC;
using NC.Serialization.JSON;
using NC.Structures;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Core;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects;

namespace NoTiming.Application.Tests.Core;

public sealed class ParticipationChangeReaderTests
{
    [Fact]
    public async Task Read_WhenTheRequestFails_ShouldThrowWithTheStatusCode()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError, "{\"errors\":[\"down\"]}");
        var reader = CreateReader(handler);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => reader.Read(7));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    [Fact]
    public async Task Read_WhenNoParticipationMatches_ShouldReturnNull()
    {
        var handler = new StubHandler(HttpStatusCode.OK, EmptyList());
        var reader = CreateReader(handler);

        var participation = await reader.Read(7);

        Assert.Null(participation);
    }

    [Fact]
    public async Task Read_ShouldListTheParticipationsOfTheEventWithTheId()
    {
        var handler = new StubHandler(HttpStatusCode.OK, EmptyList());
        var reader = CreateReader(handler, eventId: 5);

        await reader.Read(7);

        var query = Uri.UnescapeDataString(handler.Request!.RequestUri!.Query);
        Assert.Contains("EventId", query);
        Assert.Contains("eq 5", query);
        Assert.Contains("eq 7", query);
    }

    static string EmptyList()
    {
        return NC.Structures.Result.Success<IEnumerable<ParticipationModel>>([]).ToJson();
    }

    static ParticipationChangeReader CreateReader(HttpMessageHandler handler, int eventId = 5)
    {
        var client = new NHttpClient(
            new StubFactory(new HttpClient(handler)),
            new FixedClientIdentity("test-client"),
            NullLogger<NHttpClient>.Instance,
            Options.Create(new NHttpSettings { Url = "http://test.local/api" })
        );
        return new ParticipationChangeReader(client, new FixedSocketContext(eventId));
    }

    static EventInformation CreateEvent(int id)
    {
        return new EventInformation(
            new Country(1, "Bulgaria", "BG", "BUL", "bg-BG"),
            "Event",
            "Location",
            new EventSpan(DateTimeOffset.Now.Date, DateTimeOffset.Now.Date.AddDays(1), "Europe/Sofia"),
            null,
            id: id
        );
    }

    sealed class FixedClientIdentity : IClientIdentity
    {
        public FixedClientIdentity(string id)
        {
            Id = id;
        }

        public string Id { get; }
    }

    sealed class FixedSocketContext : INoTimingSocketContext
    {
        public FixedSocketContext(int eventId)
        {
            Event = CreateEvent(eventId);
        }

        public bool IsConnected => true;

        public SocketConnectionStatus Status => SocketConnectionStatus.Connected;

        public EventInformation? Event { get; }
    }

    sealed class StubFactory : IHttpClientFactory
    {
        readonly HttpClient _client;

        public StubFactory(HttpClient client)
        {
            _client = client;
        }

        public HttpClient CreateClient(string name)
        {
            return _client;
        }
    }

    sealed class StubHandler : HttpMessageHandler
    {
        readonly HttpStatusCode _status;
        readonly string _body;

        public StubHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }
}
