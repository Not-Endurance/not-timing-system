using Microsoft.JSInterop;
using MudBlazor;
using NC.Blazor.Client.Authentication.Components;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Passkeys;

/// <summary>
/// Offers a passkey to a person who has just signed in or registered with an email code and has none yet. The offer is
/// optional: the person can press "Not now", and sign-in has already succeeded.
/// </summary>
internal static class PasskeyPrompt
{
    public static async Task OfferIfNone(IPasskeyService passkeys, IJSRuntime javaScript, IDialogService dialogs)
    {
        if (!await PasskeyCeremony.IsSupported(javaScript))
        {
            return;
        }

        if ((await passkeys.List()).Count > 0)
        {
            return;
        }

        var dialog = await dialogs.ShowAsync<NPasskeyPromptDialog>(Sign_in_faster_next_time_string);
        await dialog.Result;
    }
}
