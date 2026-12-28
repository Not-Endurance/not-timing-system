namespace NoTiming.Application.Contracts.Access;

/// <summary>The authorization policies of the API and the hubs. An endpoint without one still needs a signed-in user.</summary>
public static class AccessPolicies
{
    /// <summary>The user has the Manager role.</summary>
    public const string MANAGER = "NoTimingManager";

    /// <summary>The user is a manager, or an operator of at least one event.</summary>
    public const string STAFF = "NoTimingStaff";

    /// <summary>
    /// The user is a manager, or an operator of the event that the request names. The event is the <c>eventId</c> route
    /// value, or the group of a hub connection.
    /// </summary>
    public const string RUN_EVENT = "NoTimingRunEvent";
}
