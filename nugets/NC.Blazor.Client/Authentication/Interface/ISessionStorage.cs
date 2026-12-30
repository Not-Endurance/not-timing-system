namespace NC.Blazor.Client.Authentication.Interface;

/// <summary>Keeps the session cookie on the device between runs. Each platform brings its own. The cookie signs a person in, so it is stored encrypted.</summary>
public interface ISessionStorage
{
    Task<string?> Read();

    Task Save(string cookie);

    Task Clear();
}
