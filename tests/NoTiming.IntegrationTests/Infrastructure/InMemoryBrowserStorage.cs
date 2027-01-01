using System.Collections.Concurrent;
using NC.Blazor.Client.Browser;

namespace NoTiming.IntegrationTests.Infrastructure;

/// <summary>One browser's storage. Two drivers that share it are two pages of the same browser, such as before and after a reload.</summary>
internal sealed class InMemoryBrowserStorage : IBrowserLocalStorage
{
    readonly ConcurrentDictionary<string, string> _values = new();

    public Task<IReadOnlyList<string>> ReadKeys(string prefix)
    {
        return Task.FromResult<IReadOnlyList<string>>(
            _values.Keys.Where(x => x.StartsWith(prefix, StringComparison.Ordinal)).ToArray()
        );
    }

    public Task<string?> Read(string key)
    {
        return Task.FromResult(_values.GetValueOrDefault(key));
    }

    public Task<bool> Write(string key, string? value)
    {
        if (value == null)
        {
            _values.TryRemove(key, out _);
        }
        else
        {
            _values[key] = value;
        }

        return Task.FromResult(true);
    }

    public Task Clear(string key)
    {
        return Write(key, null);
    }
}
