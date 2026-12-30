namespace NC.Blazor.Client.Authentication.Models;

public sealed class RegistrationRequest<TProfile>
    where TProfile : class, new()
{
    public string Email { get; set; } = string.Empty;

    public string GivenName { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    /// <summary>The app's own profile fields. The app's server decides which ones are required.</summary>
    public TProfile Profile { get; set; } = new();

    /// <summary>A field no person fills in. A bot does, and gets the normal answer and nothing else.</summary>
    public string Website { get; set; } = string.Empty;
}
