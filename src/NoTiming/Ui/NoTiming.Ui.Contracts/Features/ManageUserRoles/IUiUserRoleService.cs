using NoTiming.Application.Contracts.Access.Models;

namespace NoTiming.Ui.Contracts.Features.ManageUserRoles;

/// <summary>The user roles of people, for someone who may change them. The server decides what each caller may change.</summary>
public interface IUiUserRoleService
{
    /// <summary>Everyone with a user role, highest role first.</summary>
    Task<IReadOnlyList<UserRoleModel>> ReadHolders();

    /// <summary>The first people whose address contains the term.</summary>
    Task<IReadOnlyList<UserRoleModel>> Search(string email);

    /// <summary>Gives the person the role, or takes theirs away when it is null.</summary>
    Task Assign(int userId, string? role);
}
