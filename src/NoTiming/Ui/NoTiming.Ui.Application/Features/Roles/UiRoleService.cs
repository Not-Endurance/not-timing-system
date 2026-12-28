using NC.Application.HTTP;
using NC.Injection;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Ui.Contracts.Features.Roles;

namespace NoTiming.Ui.Application.Features.Roles;

public sealed class UiRoleService : IUiRoleService, IScoped
{
    const string ROLES = "roles";

    readonly ApiClient _client;

    public UiRoleService(ApiClient client)
    {
        _client = client;
    }

    public Task<IReadOnlyList<PersonRoleModel>> ReadHolders()
    {
        return Read(ROLES);
    }

    public Task<IReadOnlyList<PersonRoleModel>> Search(string email)
    {
        return Read($"{ROLES}/search?email={Uri.EscapeDataString(email)}");
    }

    public async Task Assign(int userId, string? role)
    {
        (await _client.Patch($"{ROLES}/{userId}", new RoleChangeModel { Role = role })).EnsureSuccess();
    }

    async Task<IReadOnlyList<PersonRoleModel>> Read(string endpoint)
    {
        return (await _client.Get(endpoint)).EnsureSuccess().ReadResult<PersonRoleModel[]>().Data ?? [];
    }
}
