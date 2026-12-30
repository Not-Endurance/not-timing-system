using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using NC.Blazor.Client.Authentication.Passkeys;
using NC.Blazor.Dialogs.Abstractions;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Components;

public class NPasskeyPromptDialogBehind : NDialog
{
    [Inject]
    IPasskeyService Passkeys { get; set; } = default!;

    [Inject]
    IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    protected string Description { get; set; } = string.Empty;

    protected string? Message { get; private set; }

    protected async Task CreateSafe()
    {
        Message = null;
        var description = Description.Trim();
        if (description.Length == 0)
        {
            Message = Description_required_string;
            return;
        }

        try
        {
            var outcome = await PasskeyCreation.Create(Passkeys, JavaScript, DialogService, description);
            switch (outcome)
            {
                case PasskeyCreationOutcome.Created:
                    await ConfirmDialog();
                    break;
                case PasskeyCreationOutcome.Unsupported:
                    Message = Browser_cannot_use_passkeys_string;
                    break;
                case PasskeyCreationOutcome.Cancelled:
                    Message = Passkey_not_added_string;
                    break;
                case PasskeyCreationOutcome.NotSignedIn:
                    await CancelDialog();
                    break;
                case PasskeyCreationOutcome.Declined:
                    break;
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
