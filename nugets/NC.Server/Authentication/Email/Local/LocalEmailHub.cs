using Microsoft.AspNetCore.SignalR;
using NC.Application.HTTP;

namespace NC.Server.Authentication.Email.Local;

/// <summary>
/// Sends the emails of a local server to the apps a developer has open. It has no sign-in, because the emails carry the codes
/// that people sign in with, so <see cref="LocalEmailEndpoints"/> maps it only for local development. A device on the same
/// network that can reach the developer's server can still connect.
/// </summary>
internal sealed class LocalEmailHub : Hub
{
    public const string RECEIVE_EMAIL = "ReceiveEmail";

    // Any website open in the developer's browser can open a WebSocket to localhost, and the browser names that website here.
    public override Task OnConnectedAsync()
    {
        var origin = Context.GetHttpContext()?.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !HttpHelper.IsLoopbackUrl(origin))
        {
            Context.Abort();
        }

        return Task.CompletedTask;
    }
}
