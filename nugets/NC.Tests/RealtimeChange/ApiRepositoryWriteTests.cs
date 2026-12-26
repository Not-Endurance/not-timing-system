using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NC.Application.CRUD.Ports;
using NC.Application.HTTP;
using NC.Application.Identity;
using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using NC.Domain.Exceptions;
using NC.Krud.Abstractions;
using NC.Serialization.JSON;
using NC.Storage.REST;
using NC.Structures;
using Xunit;

namespace NC.Tests.RealtimeChange;

/// <summary>
/// The repository's writes against a stub server. With a listener the cache follows the write without a read; without
/// one the repository only sends the request.
/// </summary>
public sealed class ApiRepositoryWriteTests
{
    const string BASE_URL = "http://test.local/api";

    [Fact]
    public async Task Update_WithAListener_ShouldApplyTheItemWithoutReadingIt()
    {
        var server = new RecordingHandler();
        var reads = new List<int>();
        var listener = Build(reads);
        var repository = new ThingApiRepository(CreateClient(server), listener);

        await repository.Update(new Thing { Id = 7, Name = "updated" });

        Assert.Equal(new[] { HttpMethod.Patch }, server.Methods);
        Assert.Equal("updated", listener.Cache.Single().Name);
        Assert.Empty(reads);
    }

    [Fact]
    public async Task Update_WithoutAListener_ShouldOnlySendTheRequest()
    {
        var server = new RecordingHandler();
        var repository = new ThingApiRepository(CreateClient(server), changes: null);

        await repository.Update(new Thing { Id = 7, Name = "updated" });

        Assert.Equal(new[] { HttpMethod.Patch }, server.Methods);
    }

    [Fact]
    public async Task Create_WithAListener_ShouldNotCacheTheItem()
    {
        var server = new RecordingHandler();
        var listener = Build([]);
        var repository = new ThingApiRepository(CreateClient(server), listener);

        await repository.Create(new Thing { Name = "new" });

        Assert.Equal(new[] { HttpMethod.Post }, server.Methods);
        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task Delete_WithAListener_ShouldRemoveTheCachedItem()
    {
        var server = new RecordingHandler();
        var listener = Build([]);
        listener.Replace([new Thing { Id = 7 }]);
        var repository = new ThingApiRepository(CreateClient(server), listener);

        await repository.Delete(7);

        Assert.Equal(new[] { HttpMethod.Delete }, server.Methods);
        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task DeleteMany_WithAListener_ShouldRemoveOnlyTheDeletedItems()
    {
        var server = new RecordingHandler();
        var listener = Build([]);
        listener.Replace([new Thing { Id = 1 }, new Thing { Id = 2 }, new Thing { Id = 3 }]);
        var repository = new ThingApiRepository(CreateClient(server), listener);

        await repository.DeleteMany(
            new[]
            {
                new Thing { Id = 1 },
                new Thing { Id = 2 },
            }
        );

        Assert.Equal(new[] { HttpMethod.Delete }, server.Methods);
        Assert.Equal(new[] { 3 }, listener.Cache.Select(x => x.Id));
    }

    [Fact]
    public async Task Read_WhenTheRowIsMissing_ShouldReturnNull()
    {
        var repository = new ThingApiRepository(
            CreateClient(new StatusHandler(HttpStatusCode.NotFound, string.Empty)),
            changes: null
        );

        Assert.Null(await repository.Read(7));
    }

    [Fact]
    public async Task ReadMany_WhenTheStoreFails_ShouldThrowInsteadOfReturningNothing()
    {
        var repository = new ThingApiRepository(
            CreateClient(new StatusHandler(HttpStatusCode.InternalServerError, string.Empty)),
            changes: null
        );

        await Assert.ThrowsAsync<StoreException>(() => repository.ReadMany());
    }

    [Theory]
    [InlineData(400, typeof(RequestRejectedException))]
    [InlineData(401, typeof(UnauthorizedException))]
    [InlineData(403, typeof(RefusedException))]
    [InlineData(429, typeof(RateLimitedException))]
    [InlineData(502, typeof(StoreException))]
    public async Task ReadMany_WhenTheStatusFails_ShouldThrowTheExceptionForThatStatus(int status, Type expected)
    {
        var repository = new ThingApiRepository(
            CreateClient(new StatusHandler((HttpStatusCode)status, string.Empty)),
            changes: null
        );

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => repository.ReadMany());

        Assert.IsType(expected, exception);
    }

    [Fact]
    public async Task Update_WhenTheStoreRefusesWithAMessage_ShouldThrowTheMessage()
    {
        var body = Result.Failure("Name is taken").ToJson();
        var repository = new ThingApiRepository(
            CreateClient(new StatusHandler(HttpStatusCode.OK, body)),
            changes: null
        );

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => repository.Update(new Thing { Id = 7, Name = "taken" })
        );

        Assert.Equal("Name is taken", exception.Message);
    }

    [Fact]
    public async Task Update_WhenTheStoreRefuses_ShouldLeaveTheCacheUnchanged()
    {
        var body = Result.Failure("Name is taken").ToJson();
        var listener = Build([]);
        listener.Replace([new Thing { Id = 7, Name = "current" }]);
        var repository = new ThingApiRepository(CreateClient(new StatusHandler(HttpStatusCode.OK, body)), listener);

        await Assert.ThrowsAsync<DomainException>(() => repository.Update(new Thing { Id = 7, Name = "taken" }));

        Assert.Equal("current", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Delete_WhenTheStoreRefuses_ShouldKeepTheCachedItem()
    {
        var body = Result.Failure("Still in use").ToJson();
        var listener = Build([]);
        listener.Replace([new Thing { Id = 7 }]);
        var repository = new ThingApiRepository(CreateClient(new StatusHandler(HttpStatusCode.OK, body)), listener);

        await Assert.ThrowsAsync<DomainException>(() => repository.Delete(7));

        Assert.Single(listener.Cache);
    }

    static ChangeListener<Thing> Build(List<int> reads)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        return new ChangeListener<Thing>(
            id =>
            {
                reads.Add(id);
                return Task.FromResult<Thing?>(null);
            },
            retry
        );
    }

    static NHttpClient CreateClient(HttpMessageHandler handler)
    {
        return new NHttpClient(
            new StubFactory(new HttpClient(handler)),
            new FixedClientIdentity("test-client"),
            NullLogger<NHttpClient>.Instance,
            Options.Create(new NHttpSettings { Url = BASE_URL })
        );
    }

    internal sealed class ThingModel : IKrudModel<Thing>
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public void MapFrom(Thing entity)
        {
            Id = entity.Id;
            Name = entity.Name;
        }

        public Thing MapToEntity()
        {
            return new Thing { Id = Id, Name = Name };
        }
    }

    internal sealed class ThingApiRepository : ApiRepository<Thing, ThingModel>
    {
        public ThingApiRepository(NHttpClient client, ChangeListener<Thing>? changes)
            : base("things", client, changes: changes) { }
    }

    sealed class FixedClientIdentity : IClientIdentity
    {
        public FixedClientIdentity(string id)
        {
            Id = id;
        }

        public string Id { get; }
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

    sealed class StatusHandler : HttpMessageHandler
    {
        readonly HttpStatusCode _status;
        readonly string _body;

        public StatusHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }

    sealed class RecordingHandler : HttpMessageHandler
    {
        public List<HttpMethod> Methods { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Methods.Add(request.Method);
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"errors\":[]}") }
            );
        }
    }
}
