using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;
using MudBlazor;
using NC.Application.Environments;
using NC.Application.HTTP;
using NC.Application.RPC;
using NC.Blazor.Client.Authentication.Local;
using NC.Blazor.Components.Abstractions;

namespace NC.Blazor.Client.Authentication.Components;

/// <summary>Shows each email that a server on localhost would send in a toast, so a developer can read the sign-in code.</summary>
public sealed class NLocalEmails : NComponent
{
    const string RECEIVE_EMAIL = "ReceiveEmail";
    static readonly TimeSpan RETRY_DELAY = TimeSpan.FromSeconds(8);

    readonly CancellationTokenSource _disposed = new();
    HubConnection? _connection;

    [Inject]
    NEnvironment AppEnvironment { get; set; } = default!;

    [Inject]
    IOptions<NHttpSettings> HttpSettings { get; set; } = default!;

    [Inject]
    ISnackbar Snackbar { get; set; } = default!;

    protected override void OnInitialized()
    {
        var url = LocalEmailSource.UrlFor(AppEnvironment.Environment, HttpSettings.Value.Url);
        if (url == null)
        {
            return;
        }

        _connection = new HubConnectionBuilder()
            .WithUrl(url)
            .WithAutomaticReconnect(new AutomaticReconnectSetting())
            .Build();
        _connection.On<string, string>(RECEIVE_EMAIL, (to, text) => InvokeAsync(() => Show(to, text)));
        _ = Connect(_connection);
    }

    public override void Dispose()
    {
        _disposed.Cancel();
        _ = _connection?.DisposeAsync().AsTask();
        base.Dispose();
    }

    /// <summary>Tries until the server answers. A failure isn't shown, because the server's log has the emails as well.</summary>
    async Task Connect(HubConnection connection)
    {
        while (!_disposed.IsCancellationRequested)
        {
            try
            {
                await connection.StartAsync(_disposed.Token);
                return;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                // This server doesn't print its emails.
                return;
            }
            catch (Exception)
            {
                await Task.Delay(RETRY_DELAY, _disposed.Token).ContinueWith(_ => { }, TaskScheduler.Default);
            }
        }
    }

    // The text is added as content, so markup in it is shown and not rendered. A new email replaces the last one to the same
    // address, because only the newest code works and toasts that stay open would fill the screen.
    void Show(string to, string text)
    {
        Snackbar.RemoveByKey(to);
        Snackbar.Add(
            builder => builder.AddContent(0, $"{to}: {text}"),
            Severity.Info,
            options => options.RequireInteraction = true,
            to
        );
    }
}
