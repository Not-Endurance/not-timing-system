using System.Net;
using NoTiming.IntegrationTests.Infrastructure;

namespace NoTiming.IntegrationTests;

public sealed class UiHostingTests : IClassFixture<NoTimingIntegrationFixture>
{
    readonly NoTimingIntegrationFixture _fixture;

    public UiHostingTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    string AppHost => $"app.localhost:{_fixture.NoTimingBaseUrl.Port}";

    [Fact]
    public async Task UiPage_OnTheAppOrigin_NamesTheHostEnvironment()
    {
        using var response = await GetUi(AppHost);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "<meta name=\"client-environment\" content=\"Development\" />",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task UiPage_OnLocalhost_RedirectsToTheAppOrigin()
    {
        using var response = await GetUi($"localhost:{_fixture.NoTimingBaseUrl.Port}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"http://{AppHost}/ui/", response.Headers.Location?.OriginalString);
    }

    async Task<HttpResponseMessage> GetUi(string host)
    {
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = _fixture.NoTimingBaseUrl,
        };
        using var request = new HttpRequestMessage(HttpMethod.Get, "ui/");
        request.Headers.Host = host;
        return await http.SendAsync(request);
    }
}
