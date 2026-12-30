using MudBlazor;
using NC.Application.CRUD.Ports;
using NC.Blazor.Components.Abstractions;
using NC.Blazor.Dialogs;
using NC.Blazor.Helpers;
using NC.Notify;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Ui.Contracts.Features.ManageUserRoles;
using NoTiming.Ui.Contracts.Features.Profile;

namespace NoTiming.Ui.Blazor.Features.ManageUserRoles;

public class UserRolesContentBehind : NComponent
{
    string? _searched;

    [Inject]
    IUiUserRoleService UserRoleService { get; set; } = default!;

    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    [Inject]
    INotifier Notifier { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;

    protected string? OwnRole => UserRoleHierarchy.HighestOf(ProfileContext.User?.Roles ?? []);

    protected bool CanManage => UserRoleHierarchy.Below(OwnRole).Count > 0;

    protected string Term { get; set; } = string.Empty;

    /// <summary>The people the last search found. Null before the first search.</summary>
    protected IReadOnlyList<UserRoleModel>? Found { get; private set; }

    protected IReadOnlyList<UserRoleModel> Holders { get; private set; } = [];

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await ProfileContext.Load();
            if (CanManage)
            {
                Holders = await UserRoleService.ReadHolders();
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task SearchSafe()
    {
        var term = Term.Trim();
        if (term.Length == 0)
        {
            return;
        }

        try
        {
            Found = await UserRoleService.Search(term);
            _searched = term;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task AssignSafe(UserRoleModel person, string? role)
    {
        try
        {
            if (!await Confirm(person, role))
            {
                return;
            }

            try
            {
                await UserRoleService.Assign(person.Id, role);
                Notifier.Success(Role_changed_string);
            }
            catch (RefusedException)
            {
                // Someone else changed the person, or the signed-in person's own role, since the page read them.
                Notifier.Warn(Role_not_changed_string);
            }

            await Refresh();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    async Task<bool> Confirm(UserRoleModel person, string? role)
    {
        var title = role == null ? Remove_role_string : UserRoleLabels.Of(role);
        var parameters = new DialogParameters<NConfirmationDialog>
        {
            {
                x => x.Description,
                role == null
                    ? string.Format(Remove_role_0_from_1_string, UserRoleLabels.Of(person.Role), person.Email)
                    : string.Format(Give_role_0_to_1_string, UserRoleLabels.Of(role), person.Email)
            },
            { x => x.Danger, role == null },
        };
        var dialog = await DialogService.ShowAsync<NConfirmationDialog>(title, parameters);
        return !await dialog.IsCanceled();
    }

    async Task Refresh()
    {
        Holders = await UserRoleService.ReadHolders();
        if (_searched != null)
        {
            Found = await UserRoleService.Search(_searched);
        }
    }
}
