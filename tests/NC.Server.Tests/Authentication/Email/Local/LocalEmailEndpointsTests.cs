using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NC.Server.Authentication.Email;
using NC.Server.Authentication.Email.Local;
using NC.Server.Authentication.Settings;
using Xunit;

namespace NC.Server.Tests.Authentication.Email.Local;

public sealed class LocalEmailEndpointsTests
{
    const string LOCAL_ORIGIN = "http://app.localhost:11337";
    static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData(null)]
    [InlineData(LOCAL_ORIGIN)]
    [InlineData("http://localhost:5000")]
    public async Task Map_WhenALocalAppIsConnected_ShouldSendItEachEmail(string? pageOrigin)
    {
        await using var server = await Server.Start();
        await using var app = server.Connect(pageOrigin);
        var received = new TaskCompletionSource<(string To, string Text)>();
        app.On<string, string>("ReceiveEmail", (to, text) => received.TrySetResult((to, text)));
        await app.StartAsync();

        await server.SendEmail("ana@example.test", "Your sign-in code is '123456'.");

        var email = await received.Task.WaitAsync(TIMEOUT);
        Assert.Equal(("ana@example.test", "Your sign-in code is '123456'."), email);
    }

    [Fact]
    public async Task Map_WhenAnotherWebsiteConnects_ShouldCloseTheConnection()
    {
        await using var server = await Server.Start();
        await using var website = server.Connect("https://example.test");
        var closed = new TaskCompletionSource();
        website.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        await website.StartAsync();

        await closed.Task.WaitAsync(TIMEOUT);
    }

    [Theory]
    [InlineData("Staging", "console", LOCAL_ORIGIN)]
    [InlineData("Production", "console", LOCAL_ORIGIN)]
    [InlineData("Development", "brevo", LOCAL_ORIGIN)]
    [InlineData("Development", "outbox", LOCAL_ORIGIN)]
    [InlineData("Development", "console", "https://app.example.test")]
    [InlineData("Development", "console", "")]
    public async Task Map_WhenNotLocal_ShouldNotExist(string environment, string provider, string appOrigin)
    {
        await using var server = await Server.Start(environment, provider, appOrigin);

        Assert.Equal(HttpStatusCode.NotFound, await server.Negotiate());
    }

    sealed class Server : IAsyncDisposable
    {
        public static async Task<Server> Start(
            string environment = "Development",
            string provider = "console",
            string appOrigin = LOCAL_ORIGIN
        )
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<ConsoleEmailSender>();
            builder.Services.Configure<AuthenticationSettings>(settings =>
            {
                settings.EmailProvider = provider;
                settings.AppOrigin = appOrigin;
            });
            var app = builder.Build();
            LocalEmailEndpoints.Map(app.MapGroup("/api"));
            await app.StartAsync();
            return new Server(app);
        }

        readonly WebApplication _app;
        readonly string _url;

        Server(WebApplication app)
        {
            _app = app;
            _url = $"{app.Urls.Single()}/api/local-emails";
        }

        public HubConnection Connect(string? pageOrigin)
        {
            return new HubConnectionBuilder()
                .WithUrl(
                    _url,
                    options =>
                    {
                        if (pageOrigin != null)
                        {
                            options.Headers.Add("Origin", pageOrigin);
                        }
                    }
                )
                .Build();
        }

        public Task SendEmail(string to, string text)
        {
            var message = new EmailMessage
            {
                To = to,
                Subject = "Your sign-in code",
                TextBody = text,
            };
            return _app.Services.GetRequiredService<ConsoleEmailSender>().Send(message, CancellationToken.None);
        }

        public async Task<HttpStatusCode> Negotiate()
        {
            using var http = new HttpClient();
            using var response = await http.PostAsync($"{_url}/negotiate?negotiateVersion=1", null);
            return response.StatusCode;
        }

        public ValueTask DisposeAsync()
        {
            return _app.DisposeAsync();
        }
    }
}
