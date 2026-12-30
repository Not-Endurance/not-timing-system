using NC.Blazor.Client.Authentication.Models;

namespace NC.Blazor.Client.Authentication.Interface;

/// <summary>Sign-in, registration and sign-out over the server's account routes. A refused request raises a RepositoryException carrying its status.</summary>
public interface IAccountService
{
    Task RequestSignInCode(string email);

    /// <typeparam name="TProfile">The profile the app keeps with each user.</typeparam>
    Task RequestRegistrationCode<TProfile>(RegistrationRequest<TProfile> request)
        where TProfile : class, new();

    /// <summary>Signs in with the code from the email. It also completes a registration.</summary>
    Task VerifyCode(string email, string code);

    Task SignOut();
}
