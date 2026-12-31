using System.Globalization;
using Microsoft.AspNetCore.Http;
using NC.Application.RPC;

namespace NoTiming.Api.Access;

internal static class EventRequestExtensions
{
    const string EVENT_ID = "eventId";

    /// <summary>The event that a request names, in its route or as the group of a hub connection.</summary>
    public static int? ReadEventId(this HttpRequest request)
    {
        // The route wins, so a query value can't stand in for the event that a route acts on.
        var value = request.RouteValues.TryGetValue(EVENT_ID, out var route)
            ? route?.ToString()
            : request.Query[RpcConstants.CONNECTION_GROUP_KEY].ToString();
        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }
}
