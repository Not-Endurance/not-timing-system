namespace NoTiming.Application.Contracts.Access.Models;

/// <summary>A person on the user roles page, with their highest user role. A null role means that they have none.</summary>
public sealed class UserRoleModel
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? Role { get; set; }
}
