using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NC.Application.CRUD.Ports;
using NC.Application.HTTP;
using NC.Application.Identity;
using Xunit;

namespace NC.Tests.HTTP;

public sealed class NHttpClientTests
{
    const string BASE_URL = "http://test.local/api";

    [Fact]
    public async Task PostJson_WhenJsonIsGiven_ShouldSendTheBodyUnchangedAsJson()
    {
        var stub = new StubHandler(HttpStatusCode.Accepted, string.Empty);
        var client = CreateClient(stub);

        await client.PostJson("sign-in/code", "{\"email\":\"ana@example.test\"}");

        Assert.Equal(HttpMethod.Post, stub.Request!.Method);
        Assert.EndsWith("/sign-in/code", stub.Request.RequestUri!.ToString());
        Assert.Equal("{\"email\":\"ana@example.test\"}", stub.RequestBody);
        Assert.Equal("application/json", stub.Request.Content!.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task PostJson_WhenNoJsonIsGiven_ShouldSendNoBody()
    {
        var stub = new StubHandler(HttpStatusCode.NoContent, string.Empty);
        var client = CreateClient(stub);

        await client.PostJson("sign-out");

        Assert.Null(stub.Request!.Content);
    }

    [Fact]
    public async Task GetJson_WhenRequestSucceeds_ShouldReturnTheStatusAndTheBody()
    {
        var stub = new StubHandler(HttpStatusCode.OK, "{\"signedIn\":true,\"displayName\":\"Ana Ivanova\"}");
        var client = CreateClient(stub);

        var response = await client.GetJson("me");

        Assert.Equal(HttpMethod.Get, stub.Request!.Method);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("{\"signedIn\":true,\"displayName\":\"Ana Ivanova\"}", response.Text);
    }

    [Fact]
    public async Task GetJson_WhenStatusIsRefused_ShouldReturnTheStatusAndTheBodyWithoutThrowing()
    {
        var stub = new StubHandler(HttpStatusCode.Unauthorized, "{\"error\":\"not-signed-in\"}");
        var client = CreateClient(stub);

        var response = await client.GetJson("me/profile");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal("{\"error\":\"not-signed-in\"}", response.Text);
    }

    [Fact]
    public async Task EnsureSuccess_WhenStatusIsUnauthorized_ShouldThrowUnauthorized()
    {
        var stub = new StubHandler(HttpStatusCode.Unauthorized, string.Empty);
        var response = await CreateClient(stub).GetJson("me/profile");

        await Assert.ThrowsAsync<UnauthorizedException>(() => Task.FromResult(response.EnsureSuccess()));
    }

    [Fact]
    public async Task EnsureSuccess_WhenStatusIsServerError_ShouldThrowStoreWithTheStatus()
    {
        var stub = new StubHandler(HttpStatusCode.InternalServerError, string.Empty);
        var response = await CreateClient(stub).GetJson("me/profile");

        var exception = Assert.Throws<StoreException>(() => response.EnsureSuccess());

        Assert.Equal(500, exception.StatusCode);
    }

    [Fact]
    public async Task GetJson_WhenNoAnswerComesBack_ShouldStillThrow()
    {
        var client = CreateClient(new FailingHandler());

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetJson("me"));
    }

    [Fact]
    public async Task PatchJson_ShouldSendPatchWithTheBodyAsJson()
    {
        var stub = new StubHandler(HttpStatusCode.OK, "{}");
        var client = CreateClient(stub);

        var response = await client.PatchJson("me/passkeys/1", "{\"name\":\"Laptop\"}");

        Assert.Equal(HttpMethod.Patch, stub.Request!.Method);
        Assert.EndsWith("/me/passkeys/1", stub.Request.RequestUri!.ToString());
        Assert.Equal("{\"name\":\"Laptop\"}", stub.RequestBody);
        Assert.Equal("application/json", stub.Request.Content!.Headers.ContentType!.MediaType);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task DeleteJson_ShouldSendDeleteWithNoBody()
    {
        var stub = new StubHandler(HttpStatusCode.NoContent, string.Empty);
        var client = CreateClient(stub);

        var response = await client.DeleteJson("me/passkeys/1");

        Assert.Equal(HttpMethod.Delete, stub.Request!.Method);
        Assert.Null(stub.Request.Content);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task GetJson_WhenRequestIsSent_ShouldAttachTheClientIdentityHeader()
    {
        var stub = new StubHandler(HttpStatusCode.OK, "{}");
        var client = CreateClient(stub, new FixedClientIdentity("client-1"));

        await client.GetJson("me");

        Assert.Equal("client-1", stub.Request!.Headers.GetValues(ClientIdentityHeaders.CLIENT_ID).Single());
    }

    [Fact]
    public async Task Delete_WhenRequestIsSent_ShouldAttachTheClientIdentityHeader()
    {
        var stub = new StubHandler(HttpStatusCode.NoContent, string.Empty);
        var client = CreateClient(stub, new FixedClientIdentity("client-2"));

        await client.Delete("me/passkeys/1");

        Assert.Equal("client-2", stub.Request!.Headers.GetValues(ClientIdentityHeaders.CLIENT_ID).Single());
    }

    static NHttpClient CreateClient(HttpMessageHandler handler, IClientIdentity? identity = null)
    {
        var factory = new StubFactory(new HttpClient(handler));
        return new NHttpClient(
            factory,
            identity ?? new FixedClientIdentity("test-client"),
            NullLogger<NHttpClient>.Instance,
            Options.Create(new NHttpSettings { Url = BASE_URL })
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

    sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            throw new HttpRequestException("connection refused");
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

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Request = request;
            RequestBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent(_body) };
        }
    }
}
