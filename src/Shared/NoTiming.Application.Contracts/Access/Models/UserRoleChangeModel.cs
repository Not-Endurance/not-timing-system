namespace NoTiming.Application.Contracts.Access.Models;

/// <summary>The user role to give a person. Null takes their role away.</summary>
public sealed class UserRoleChangeModel
{
    public string? Role { get; set; }
}
