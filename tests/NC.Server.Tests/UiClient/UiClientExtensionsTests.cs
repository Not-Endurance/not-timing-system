using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using NC.Server.UiClient;
using Xunit;

namespace NC.Server.Tests.UiClient;

public sealed class UiClientExtensionsTests
{
    const string ORIGIN = "http://app.localhost:11337";
    const string ENVIRONMENT_META = "<meta name=\"client-environment\"";

    [Fact]
    public async Task ServeUiClient_WhenClientEnvironmentIsSet_ShouldWriteItIntoThePage()
    {
        await using var server = await Server.Start(settings => settings.ClientEnvironment = "Development");

        using var response = await server.Get("/ui/", "localhost:11337");

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<head><meta name=\"client-environment\" content=\"Development\" />", html);
    }

    [Fact]
    public async Task ServeUiClient_WhenClientEnvironmentHasMarkup_ShouldEncodeIt()
    {
        await using var server = await Server.Start(settings => settings.ClientEnvironment = "\"><script>");

        using var response = await server.Get("/ui/", "localhost:11337");

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("content=\"&quot;&gt;&lt;script&gt;\"", html);
    }

    [Fact]
    public async Task ServeUiClient_WhenClientEnvironmentIsNotSet_ShouldLeaveItOut()
    {
        await using var server = await Server.Start(_ => { });

        using var response = await server.Get("/ui/", "localhost:11337");

        Assert.DoesNotContain(ENVIRONMENT_META, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("localhost:11337")]
    [InlineData("127.0.0.1:11337")]
    [InlineData("[::1]:11337")]
    public async Task ServeUiClient_WhenPageLoadsOnAnotherLoopbackHost_ShouldRedirectToOrigin(string host)
    {
        await using var server = await Server.Start(settings => settings.Origin = ORIGIN);

        using var response = await server.Get("/ui/performance?lap=2", host);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("http://app.localhost:11337/ui/performance?lap=2", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task ServeUiClient_WhenPageLoadsOnOrigin_ShouldServeIt()
    {
        await using var server = await Server.Start(settings => settings.Origin = ORIGIN);

        using var response = await server.Get("/ui/", "app.localhost:11337");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ServeUiClient_WhenPageLoadsOnANetworkAddress_ShouldServeIt()
    {
        // Another device on the network can't reach the developer's loopback origin.
        await using var server = await Server.Start(settings => settings.Origin = ORIGIN);

        using var response = await server.Get("/ui/", "192.168.1.20:11337");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ServeUiClient_WhenOriginIsNotSet_ShouldServeOnAnyHost()
    {
        await using var server = await Server.Start(_ => { });

        using var response = await server.Get("/ui/", "localhost:11337");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    sealed class Server : IAsyncDisposable
    {
        public static async Task<Server> Start(Action<UiClientSettings> configure)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var app = builder.Build();
            app.ServeUiClient(settings =>
            {
                settings.FileProvider = new IndexOnlyFiles();
                settings.PathPrefix = "ui";
                configure(settings);
            });
            await app.StartAsync();
            return new Server(app);
        }

        readonly WebApplication _app;
        readonly HttpClient _http;

        Server(WebApplication app)
        {
            _app = app;
            _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                BaseAddress = new Uri(app.Urls.Single()),
            };
        }

        public async Task<HttpResponseMessage> Get(string path, string host)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Host = host;
            return await _http.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            _http.Dispose();
            await _app.DisposeAsync();
        }
    }

    sealed class IndexOnlyFiles : IFileProvider
    {
        public IDirectoryContents GetDirectoryContents(string subpath)
        {
            return NotFoundDirectoryContents.Singleton;
        }

        public IFileInfo GetFileInfo(string subpath)
        {
            return subpath == "index.html" ? new IndexFile() : new NotFoundFileInfo(subpath);
        }

        public IChangeToken Watch(string filter)
        {
            return NullChangeToken.Singleton;
        }
    }

    sealed class IndexFile : IFileInfo
    {
        static readonly byte[] HTML = Encoding.UTF8.GetBytes("<html><head><base href=\"/\" /></head></html>");

        public bool Exists => true;
        public long Length => HTML.Length;
        public string? PhysicalPath => null;
        public string Name => "index.html";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public bool IsDirectory => false;

        public Stream CreateReadStream()
        {
            return new MemoryStream(HTML);
        }
    }
}
