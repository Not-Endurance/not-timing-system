using MudBlazor;
using NC.Application.CRUD.Ports;
using NC.Blazor.Components.Abstractions;
using NC.Blazor.Dialogs;
using NC.Blazor.Helpers;
using NC.Notify;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Ui.Contracts.Features.Profile;
using NoTiming.Ui.Contracts.Features.Roles;

namespace NoTiming.Ui.Blazor.Features.Roles;

public class RolesContentBehind : NComponent
{
    string? _searched;

    [Inject]
    IUiRoleService RoleService { get; set; } = default!;

    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    [Inject]
    INotifier Notifier { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;

    protected string? OwnRole => RoleHierarchy.HighestOf(ProfileContext.User?.Roles ?? []);

    protected bool CanManage => RoleHierarchy.Below(OwnRole).Count > 0;

    protected string Term { get; set; } = string.Empty;

    /// <summary>The people the last search found. Null before the first search.</summary>
    protected IReadOnlyList<PersonRoleModel>? Found { get; private set; }

    protected IReadOnlyList<PersonRoleModel> Holders { get; private set; } = [];

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await ProfileContext.Load();
            if (CanManage)
            {
                Holders = await RoleService.ReadHolders();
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
            Found = await RoleService.Search(term);
            _searched = term;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task AssignSafe(PersonRoleModel person, string? role)
    {
        try
        {
            if (!await Confirm(person, role))
            {
                return;
            }

            try
            {
                await RoleService.Assign(person.Id, role);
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

    async Task<bool> Confirm(PersonRoleModel person, string? role)
    {
        var title = role == null ? Remove_role_string : RoleLabels.Of(role);
        var parameters = new DialogParameters<NConfirmationDialog>
        {
            {
                x => x.Description,
                role == null
                    ? string.Format(Remove_role_0_from_1_string, RoleLabels.Of(person.Role), person.Email)
                    : string.Format(Give_role_0_to_1_string, RoleLabels.Of(role), person.Email)
            },
            { x => x.Danger, role == null },
        };
        var dialog = await DialogService.ShowAsync<NConfirmationDialog>(title, parameters);
        return !await dialog.IsCanceled();
    }

    async Task Refresh()
    {
        Holders = await RoleService.ReadHolders();
        if (_searched != null)
        {
            Found = await RoleService.Search(_searched);
        }
    }
}
