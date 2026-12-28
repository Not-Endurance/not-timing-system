namespace NoTiming.Application.Contracts.Access.Models;

/// <summary>A person on the roles page, with their highest access role. A null role means that they have none.</summary>
public sealed class PersonRoleModel
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? Role { get; set; }
}
