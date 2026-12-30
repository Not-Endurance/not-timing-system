using Microsoft.JSInterop;

namespace NC.Blazor.Client.Authentication.Passkeys;

/// <summary>
/// The browser's passkey ceremonies, through passkeys.js. The options and the answers are the WebAuthn JSON form. A
/// person who cancels the browser's prompt makes the call throw a JSException, which the components report as a retry.
/// </summary>
internal static class PasskeyCeremony
{
    const string SCRIPT = "./_content/NC.Blazor.Client/passkeys.js";

    public static Task<bool> IsSupported(IJSRuntime js)
    {
        return Invoke<bool>(js, "isSupported");
    }

    public static Task<string> Create(IJSRuntime js, string optionsJson)
    {
        return Invoke<string>(js, "create", optionsJson);
    }

    public static Task<string> Get(IJSRuntime js, string optionsJson)
    {
        return Invoke<string>(js, "get", optionsJson);
    }

    static async Task<T> Invoke<T>(IJSRuntime js, string function, params object?[] arguments)
    {
        await using var script = await js.InvokeAsync<IJSObjectReference>("import", SCRIPT);
        return await script.InvokeAsync<T>(function, arguments);
    }
}
