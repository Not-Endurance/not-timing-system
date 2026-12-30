using NC.Application.HTTP;
using NC.Injection;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Ui.Contracts.Features.ManageUserRoles;

namespace NoTiming.Ui.Application.Features.ManageUserRoles;

public sealed class UiUserRoleService : IUiUserRoleService, IScoped
{
    const string USER_ROLES = "user-roles";

    readonly ApiClient _client;

    public UiUserRoleService(ApiClient client)
    {
        _client = client;
    }

    public Task<IReadOnlyList<UserRoleModel>> ReadHolders()
    {
        return Read(USER_ROLES);
    }

    public Task<IReadOnlyList<UserRoleModel>> Search(string email)
    {
        return Read($"{USER_ROLES}/search?email={Uri.EscapeDataString(email)}");
    }

    public async Task Assign(int userId, string? role)
    {
        (await _client.Patch($"{USER_ROLES}/{userId}", new UserRoleChangeModel { Role = role })).EnsureSuccess();
    }

    async Task<IReadOnlyList<UserRoleModel>> Read(string endpoint)
    {
        return (await _client.Get(endpoint)).EnsureSuccess().ReadResult<UserRoleModel[]>().Data ?? [];
    }
}
