using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using NC.Server.Authentication.Requests;

namespace NC.Server.Authentication.Interface;

public static class StateChangeGuardExtensions
{
    /// <summary>
    /// Refuses state-changing requests from other sites on the app's own endpoints, by the rule the sign-in routes use. An
    /// endpoint that acts on the session cookie needs it, because a browser attaches the cookie whoever sends the request.
    /// </summary>
    public static TBuilder GuardStateChanges<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter<TBuilder, StateChangeGuard>();
    }
}
