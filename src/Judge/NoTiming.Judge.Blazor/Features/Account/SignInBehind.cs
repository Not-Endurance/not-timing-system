using NC.Blazor.Components.Abstractions;
using NoTiming.Blazor.Components.Authentication;
using NoTiming.Judge.Contracts.Features.Account;

namespace NoTiming.Judge.Blazor.Features.Account;

public class SignInBehind : NComponent
{
    [Inject]
    IAccountService Account { get; set; } = default!;

    protected string Email { get; set; } = string.Empty;

    protected string Code { get; set; } = string.Empty;

    protected bool CodeSent { get; private set; }

    protected string? Message { get; private set; }

    protected void ChangeEmail()
    {
        CodeSent = false;
        Code = string.Empty;
        Message = null;
    }

    protected async Task SendCodeSafe()
    {
        Message = null;
        try
        {
            await Account.RequestCode(Email);
            CodeSent = true;
        }
        catch (Exception ex) when (AccountMessages.For(ex) is { } message)
        {
            Message = message;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task VerifySafe()
    {
        Message = null;
        try
        {
            // The layout sees the new session and opens the app.
            await Account.VerifyCode(Email, Code.Trim());
        }
        catch (Exception ex) when (AccountMessages.For(ex) is { } message)
        {
            Message = message;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
