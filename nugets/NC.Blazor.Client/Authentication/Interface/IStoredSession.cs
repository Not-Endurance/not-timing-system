namespace NC.Blazor.Client.Authentication.Interface;

/// <summary>
/// The session of an app that has no browser to keep its cookies. There is one for the app, so a reload of the page keeps
/// the person signed in.
/// </summary>
public interface IStoredSession
{
    /// <summary>Raised when the person signs in or out, and when the server no longer accepts the session.</summary>
    event Action? Changed;

    bool IsSignedIn { get; }

    /// <summary>Restores the session kept from an earlier run, if there is one.</summary>
    Task Restore();
}
