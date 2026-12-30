namespace NC.Blazor.Client.Authentication.Models;

/// <summary>A passkey of the signed-in person.</summary>
public sealed class Passkey
{
    public string Id { get; set; } = string.Empty;

    public string? Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }
}
