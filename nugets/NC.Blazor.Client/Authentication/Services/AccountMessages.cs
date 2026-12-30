using System.Net;
using NC.Application.CRUD.Ports;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Services;

/// <summary>The words the sign-in components show for a refused request. The reason is never more specific than the server's.</summary>
internal static class AccountMessages
{
    public static string? For(Exception exception)
    {
        if (exception is not RepositoryException { StatusCode: { } status })
        {
            return null;
        }

        return (HttpStatusCode)status switch
        {
            HttpStatusCode.BadRequest => Check_details_string,
            HttpStatusCode.Unauthorized => Code_not_right_or_expired_string,
            HttpStatusCode.TooManyRequests => Too_many_codes_requested_string,
            HttpStatusCode.Forbidden => Request_could_not_be_checked_string,
            _ => null,
        };
    }
}
