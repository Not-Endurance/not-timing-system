namespace NC.Blazor.Client.Authentication.Components;

public enum SignInStep
{
    /// <summary>The choice between a passkey and an email code.</summary>
    Method = 1,

    /// <summary>The address to send the code to.</summary>
    Email = 2,

    /// <summary>The code from the email.</summary>
    Code = 3,
}
