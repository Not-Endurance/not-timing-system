using NC.Application.Environments;

namespace NoTiming.Ui.Application.Configuration;

// The Ui calls the origin that serves it. Only the standalone dev server hosts no API, so only there do the
// localhostsettings files name another server. The dev server serves the Ui at the root; the Shell serves it under /ui/.
public static class LocalhostSettings
{
    static readonly string[] ENVIRONMENTS = 
    [
        NEnvionmentNames.DEVELOPMENT,
        NEnvionmentNames.STAGING,
        NEnvionmentNames.PRODUCTION,
    ];

    public static string? FileFor(string baseAddress, string environment)
    {
        var address = new Uri(baseAddress);
        var isDevServer = address.IsLoopback && address.AbsolutePath == "/";
        return isDevServer && ENVIRONMENTS.Contains(environment) ? $"localhostsettings.{environment}.json" : null;
    }
}
