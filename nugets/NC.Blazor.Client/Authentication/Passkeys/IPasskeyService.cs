using NC.Blazor.Client.Authentication.Models;

namespace NC.Blazor.Client.Authentication.Passkeys;

/// <summary>
/// Passkeys: signing in with one, and the passkeys of the signed-in user. The credentials are the WebAuthn JSON the
/// browser produced. A refused request raises a RepositoryException carrying its status.
/// </summary>
internal interface IPasskeyService
{
    Task<string> SignInOptions();

    Task SignIn(string credentialJson);

    Task<string> EnrolOptions();

    Task Enrol(string credentialJson, string? name);

    Task<IReadOnlyList<Passkey>> List();

    Task Rename(string id, string name);

    Task Remove(string id);
}
