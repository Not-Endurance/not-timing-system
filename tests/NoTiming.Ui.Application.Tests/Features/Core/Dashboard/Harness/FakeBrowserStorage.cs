using NC.Blazor.Client.Browser;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard.Harness;

internal sealed class FakeBrowserStorage : IBrowserLocalStorage
{
    readonly Dictionary<string, string> _values = [];

    public bool IsFull { get; set; }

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
            _values.Remove(key);
            return Task.FromResult(true);
        }

        if (!IsFull)
        {
            _values[key] = value;
        }

        return Task.FromResult(!IsFull);
    }

    public Task Clear(string key)
    {
        return Write(key, null);
    }
}
