using NoTiming.Application.Contracts.Access.Models;

namespace NoTiming.Ui.Contracts.Features.Roles;

/// <summary>The access roles of people, for someone who may change them. The server decides what each caller may change.</summary>
public interface IUiRoleService
{
    /// <summary>Everyone with an access role, highest role first.</summary>
    Task<IReadOnlyList<PersonRoleModel>> ReadHolders();

    /// <summary>The first people whose address contains the term.</summary>
    Task<IReadOnlyList<PersonRoleModel>> Search(string email);

    /// <summary>Gives the person the role, or takes theirs away when it is null.</summary>
    Task Assign(int userId, string? role);
}
