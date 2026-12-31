using NC.Application.Environments;
using NC.Blazor.Client.Authentication.Interface;
using NC.Injection;

namespace NoTiming.Judge.MAUI.Platforms.Windows.Services;

/// <summary>Keeps the session in the platform's secure storage, which encrypts it for the current Windows user.
/// Each environment has its own session, because a server only accepts the sessions it started.</summary>
public sealed class SecureSessionStorage : ISessionStorage, ISingleton
{
    readonly string _key;

    public SecureSessionStorage(NEnvironment environment)
    {
        _key = $"account.session.{environment.Environment}";
    }

    public Task<string?> Read()
    {
        return SecureStorage.Default.GetAsync(_key);
    }

    public Task Save(string cookie)
    {
        return SecureStorage.Default.SetAsync(_key, cookie);
    }

    public Task Clear()
    {
        SecureStorage.Default.Remove(_key);
        return Task.CompletedTask;
    }
}
