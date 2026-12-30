using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;

namespace NoTiming.Ui.Blazor.Features.ManageUserRoles;

public class UserRoleBehind : NComponent
{
    protected bool CanChange => UserRoleHierarchy.CanChange(OwnRole, Person.Role);

    protected IEnumerable<string> Choices => UserRoleHierarchy.Below(OwnRole).Where(x => x != Person.Role);

    [Parameter, EditorRequired]
    public UserRoleModel Person { get; set; } = default!;

    /// <summary>The highest role of the signed-in person, which limits what the menu offers.</summary>
    [Parameter, EditorRequired]
    public string? OwnRole { get; set; }

    /// <summary>Raised with the chosen role, or null to take the role away.</summary>
    [Parameter]
    public EventCallback<string?> OnAssign { get; set; }
}
