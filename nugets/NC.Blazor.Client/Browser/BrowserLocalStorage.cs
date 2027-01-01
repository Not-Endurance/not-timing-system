using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace NC.Blazor.Client.Browser;

internal class BrowserLocalStorage : IBrowserLocalStorage
{
    const string LOCAL_STORAGE_GET_ITEM_FUNCTION = "localStorage.getItem";
    const string LOCAL_STORAGE_SET_ITEM_FUNCTION = "localStorage.setItem";
    const string LOCAL_STORAGE_REMOVE_ITEM_FUNCTION = "localStorage.removeItem";
    const string LOCAL_STORAGE_KEY_FUNCTION = "localStorage.key";

    readonly IJSRuntime _jsRuntime;
    readonly ILogger<BrowserLocalStorage> _logger;

    public BrowserLocalStorage(IJSRuntime jsRuntime, ILogger<BrowserLocalStorage> logger)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    public async Task<IReadOnlyList<string>> ReadKeys(string prefix)
    {
        var keys = new List<string>();
        for (var index = 0; await ReadKey(index) is { } key; index++)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    public async Task Clear(string key)
    {
        await Write(key, null);
    }

    public async Task<string?> Read(string key)
    {
        return await _jsRuntime.InvokeAsync<string?>(LOCAL_STORAGE_GET_ITEM_FUNCTION, key);
    }

    public async Task<bool> Write(string key, string? value)
    {
        try
        {
            if (_jsRuntime is IJSInProcessRuntime jsInProcessRuntime)
            {
                if (value is null)
                {
                    jsInProcessRuntime.InvokeVoid(LOCAL_STORAGE_REMOVE_ITEM_FUNCTION, key);
                    return true;
                }

                jsInProcessRuntime.InvokeVoid(LOCAL_STORAGE_SET_ITEM_FUNCTION, key, value);
                return true;
            }

            if (value is null)
            {
                await _jsRuntime.InvokeVoidAsync(LOCAL_STORAGE_REMOVE_ITEM_FUNCTION, key);
                return true;
            }

            await _jsRuntime.InvokeVoidAsync(LOCAL_STORAGE_SET_ITEM_FUNCTION, key, value);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to update browser storage key {Key}.", key);
            return false;
        }
    }

    /// <summary>The key at a position, or null after the last one.</summary>
    async Task<string?> ReadKey(int index)
    {
        return await _jsRuntime.InvokeAsync<string?>(LOCAL_STORAGE_KEY_FUNCTION, index);
    }
}

/// <summary>
/// Text kept in this browser under a key. It outlives the page and a closed tab. The person can clear it, and a browser
/// can refuse to store more.
/// </summary>
public interface IBrowserLocalStorage
{
    /// <summary>The stored keys that start with the prefix, in no particular order.</summary>
    Task<IReadOnlyList<string>> ReadKeys(string prefix);
    Task<string?> Read(string key);

    /// <summary>Returns false when the browser did not store the value, for example because its storage is full.</summary>
    Task<bool> Write(string key, string? value);
    Task Clear(string key);
}
