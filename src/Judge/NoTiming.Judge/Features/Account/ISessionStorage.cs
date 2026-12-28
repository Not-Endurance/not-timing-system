namespace NoTiming.Judge.Features.Account;

/// <summary>Keeps the session cookie on this computer between runs. The cookie signs a person in, so it is stored encrypted.</summary>
public interface ISessionStorage
{
    Task<string?> Read();

    Task Save(string cookie);

    Task Clear();
}
