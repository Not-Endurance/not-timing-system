using NC.Application.Environments;
using NC.Application.HTTP;

namespace NC.Blazor.Client.Authentication.Local;

/// <summary>Where the app hears the emails of its server: only an app in Development whose server is on localhost does.</summary>
internal static class LocalEmailSource
{
    /// <summary>The address of the server's local emails, or null when the app must not listen.</summary>
    public static string? UrlFor(string environment, string? apiUrl)
    {
        return environment == NEnvionmentNames.DEVELOPMENT && HttpHelper.IsLoopbackUrl(apiUrl)
            ? $"{apiUrl!.TrimEnd('/')}/local-emails"
            : null;
    }
}
