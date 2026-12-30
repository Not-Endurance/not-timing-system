using NC.Blazor.Client.Authentication.Interface;

namespace NoTiming.IntegrationTests.Infrastructure;

/// <summary>Stands in for the platform's secure storage. It starts with the session a scenario gives, as if kept from an earlier run.</summary>
internal sealed class InMemorySessionStorage : ISessionStorage
{
    public InMemorySessionStorage(string? cookie = null)
    {
        Cookie = cookie;
    }

    public string? Cookie { get; private set; }

    public Task<string?> Read()
    {
        return Task.FromResult(Cookie);
    }

    public Task Save(string cookie)
    {
        Cookie = cookie;
        return Task.CompletedTask;
    }

    public Task Clear()
    {
        Cookie = null;
        return Task.CompletedTask;
    }
}
