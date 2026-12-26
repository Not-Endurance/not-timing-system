using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NC.Application.HTTP;
using NC.Application.Identity;
using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using NC.Krud.Abstractions;
using NC.Storage.REST;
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

    sealed class RecordingHandler : HttpMessageHandler
    {
        public List<HttpMethod> Methods { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Methods.Add(request.Method);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
        }
    }
}
