using Microsoft.JSInterop;
using MudBlazor;
using NC.Application.CRUD.Ports;
using NC.Blazor.Dialogs;
using NC.Blazor.Helpers;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Passkeys;

/// <summary>
/// Creates a passkey for the signed-in person. The browser must support passkeys, the person must accept the warning
/// about shared devices, and then the browser's ceremony runs. The passkeys component and the prompt after sign-in both use it.
/// </summary>
internal static class PasskeyCreation
{
    public static async Task<PasskeyCreationOutcome> Create(
        IPasskeyService passkeys,
        IJSRuntime javaScript,
        IDialogService dialogs,
        string description
    )
    {
        if (!await PasskeyCeremony.IsSupported(javaScript))
        {
            return PasskeyCreationOutcome.Unsupported;
        }

        if (!await AcceptWarning(dialogs))
        {
            return PasskeyCreationOutcome.Declined;
        }

        try
        {
            var options = await passkeys.EnrolOptions();
            var credential = await PasskeyCeremony.Create(javaScript, options);
            await passkeys.Enrol(credential, description);
            return PasskeyCreationOutcome.Created;
        }
        catch (JSException)
        {
            return PasskeyCreationOutcome.Cancelled;
        }
        catch (UnauthorizedException)
        {
            return PasskeyCreationOutcome.NotSignedIn;
        }
    }

    static async Task<bool> AcceptWarning(IDialogService dialogs)
    {
        var parameters = new DialogParameters<NConfirmationDialog>
        {
            { x => x.Description, Passkey_device_question_string },
            { x => x.Warning, Passkey_shared_device_warning_string },
            { x => x.ConfirmationPrompt, string.Format(Type_phrase_to_enable_string, I_understand_string) },
            { x => x.ConfirmationPhrase, I_understand_string },
            { x => x.ConfirmText, Add_passkey_to_device_string },
            { x => x.Danger, false },
        };
        var dialog = await dialogs.ShowAsync<NConfirmationDialog>(Add_passkey_to_device_string, parameters);
        return !await dialog.IsCanceled();
    }
}
