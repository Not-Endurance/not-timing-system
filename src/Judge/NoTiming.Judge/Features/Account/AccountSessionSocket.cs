using System.Net;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NC.Application.RPC;
using NC.Application.RPC.SignalR;
using NC.Notify;

namespace NoTiming.Judge.Features.Account;

/// <summary>Judge's hub connection, made as the person who is signed in.</summary>
public sealed class AccountSessionSocket : SignalRSocket
{
    readonly AccountSession _session;
    readonly Uri _host;

    public AccountSessionSocket(
        AccountSession session,
        IOptions<RpcSettings> options,
        INotifier notifier,
        ILogger<SignalRSocket>? logger = null,
        ILoggerFactory? loggerFactory = null
    )
        : base(options, notifier, accessTokenProvider: null, logger, loggerFactory)
    {
        _session = session;
        _host = new Uri(options.Value.Host!);
    }

    protected override void ConfigureHttpConnection(HttpConnectionOptions options)
    {
        var cookie = _session.Cookie;
        if (cookie == null)
        {
            return;
        }

        var separator = cookie.IndexOf('=');
        options.Cookies.Add(_host, new Cookie(cookie[..separator], cookie[(separator + 1)..]));
    }
}
