namespace NoTiming.Judge.Contracts.Features.Account;

/// <summary>Signs the person at this computer in and out of Judge. Every request Judge makes is made as that person.</summary>
public interface IAccountService
{
    /// <summary>Raised when the person signs in or out, and when the server no longer accepts the session.</summary>
    event Action? Changed;

    bool IsSignedIn { get; }

    /// <summary>Restores the session kept on this computer, if there is one.</summary>
    Task Restore();

    Task RequestCode(string email);

    Task VerifyCode(string email, string code);

    Task SignOut();
}
