namespace NoTiming.Application.Contracts.Access.Models;

/// <summary>The access role to give a person. Null takes their role away.</summary>
public sealed class RoleChangeModel
{
    public string? Role { get; set; }
}
