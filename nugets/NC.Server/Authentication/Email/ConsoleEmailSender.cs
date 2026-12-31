using Microsoft.AspNetCore.SignalR;
using NC.Server.Authentication.Email.Local;

namespace NC.Server.Authentication.Email;

/// <summary>Writes to the terminal of a developer and to the apps they have open on localhost. Non-production only.</summary>
internal sealed class ConsoleEmailSender : IEmailSender
{
    readonly IHubContext<LocalEmailHub> _localApps;

    public ConsoleEmailSender(IHubContext<LocalEmailHub> localApps)
    {
        _localApps = localApps;
    }

    public Task Send(EmailMessage message, CancellationToken cancellationToken)
    {
        Console.WriteLine($"[email] to {message.To}: {message.Subject}");
        Console.WriteLine(message.TextBody);
        return _localApps.Clients.All.SendAsync(
            LocalEmailHub.RECEIVE_EMAIL,
            message.To,
            message.TextBody,
            cancellationToken
        );
    }
}
