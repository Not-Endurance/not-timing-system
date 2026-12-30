using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor;
using NC.Blazor.Components.Abstractions;
using NC.Blazor.Dialogs;
using NC.Blazor.Helpers;
using NC.Domain.Exceptions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Setup.Aggregates;
using NoTiming.Judge.Blazor.Features.Setup.StartValidation;
using NoTiming.Judge.Blazor.Layout.Drawer.Reset;
using NoTiming.Judge.Contracts.Features.Core;

namespace NoTiming.Judge.Blazor.Features;

public class JudgeHomeContentBehind : NStatefulComponent
{
    ClaimsPrincipal _user = new();

    [Inject]
    AuthenticationStateProvider Authentication { get; set; } = default!;

    [Inject]
    protected IDialogService DialogService { get; set; } = default!;

    [Inject]
    protected IDashService DashService { get; set; } = default!;

    [Inject]
    protected INoTimingSocketService SocketService { get; set; } = default!;

    [Inject]
    protected IActiveEventsContext ActiveEventContext { get; set; } = default!;

    protected int ActiveEventInformationCount { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await Observe(SocketService);
        await Observe(ActiveEventContext);
        try
        {
            _user = (await Authentication.GetAuthenticationStateAsync()).User;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected bool ShowStartButton(ConfigureEvent configureEvent)
    {
        return !ActiveEventContext.IsActive(configureEvent) && CanOperate(configureEvent);
    }

    protected bool ShowEditButton(ConfigureEvent configureEvent)
    {
        return ShowStartButton(configureEvent) && !ShowResetTimingButton(configureEvent);
    }

    protected bool ShowViewButton(ConfigureEvent configureEvent)
    {
        return ActiveEventContext.IsActive(configureEvent) || !CanOperate(configureEvent);
    }

    protected bool ShowResetTimingButton(ConfigureEvent configureEvent)
    {
        return SocketService.Event?.Id == configureEvent.Id && CanOperate(configureEvent);
    }

    protected async Task Start(ConfigureEvent configureEvent)
    {
        try
        {
            var validation = await DashService.Validate(configureEvent.Id);
            if (validation.Data?.Any() == true)
            {
                var parameters = new DialogParameters<StartValidationDialog>
                {
                    { x => x.InitialValidation, validation },
                    { x => x.ConfigureEventId, configureEvent.Id },
                };
                var dialog = await DialogService.ShowAsync<StartValidationDialog>(Start_string, parameters);
                if (await dialog.IsCanceled())
                {
                    return;
                }
            }

            await DashService.Start(configureEvent.Id);
        }
        catch (DomainException ex)
        {
            await DialogService.ShowMessageBox(Start_string, ex.Message);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task OpenResetTimingDialog(ConfigureEvent configureEvent)
    {
        if (!ShowResetTimingButton(configureEvent))
        {
            return;
        }

        try
        {
            var dialog = await DialogService.ShowAsync<NConfirmationDialog>(
                Hard_reset_string,
                HardResetConfirmation.Parameters()
            );
            if (await dialog.IsCanceled())
            {
                return;
            }

            await DashService.Reset();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    bool CanOperate(ConfigureEvent configureEvent)
    {
        return ConfigureEventAccess.CanOperate(_user, configureEvent);
    }
}
