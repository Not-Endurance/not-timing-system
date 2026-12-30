using Microsoft.Extensions.FileProviders;

namespace NC.Server.UiClient;

public class UiClientSettings
{
    // Files to serve. Null serves the application's web root.
    public IFileProvider? FileProvider { get; set; }

    // The path the client is served under, for example "ui". The client is served at /{PathPrefix}/ and the root
    // redirects there. Required.
    public string PathPrefix { get; set; } = string.Empty;

    // The environment the client runs in, for example "Development". Written into index.html as a client-environment meta
    // tag, because a published WebAssembly client can't read it from a response header. Null writes no tag.
    public string? ClientEnvironment { get; set; }

    // The local origin the client is used from, for example "http://app.localhost:11337". A page opened on another
    // loopback host is redirected there; pages opened from other machines are not. Null redirects nothing.
    public string? Origin { get; set; }
}
