using System.Linq.Expressions;
using NC.Application.HTTP;
using NC.Exceptions;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Core;

/// <summary>
/// Reads one participation for the change listener straight from the client. Unlike the repository, a request that
/// fails throws instead of returning nothing, so a failure is never mistaken for a participation that does not exist.
/// </summary>
public sealed class ParticipationChangeReader
{
    const string ENDPOINT = "participations";

    readonly NHttpClient _client;
    readonly INoTimingSocketContext _socketContext;

    public ParticipationChangeReader(NHttpClient client, INoTimingSocketContext socketContext)
    {
        _client = client;
        _socketContext = socketContext;
    }

    /// <summary>
    /// The participation with this Id in the current event, or null when the read succeeded and found none. Throws
    /// when the request failed.
    /// </summary>
    public async Task<Participation?> Read(int id)
    {
        var eventId = GuardHelper.ThrowIfDefault(_socketContext.Event?.Id);

        // The event and the Id are both sent as list filters. The get-by-id route ignores the event on the server,
        // so it must not be used here.
        Expression<Func<Participation, bool>>[] filters =
        [
            participation => participation.EventId == eventId,
            participation => participation.Id == id,
        ];
        var endpoint = HttpHelper.AddQueryString(ENDPOINT, ODataApiFilterAdapter.ParseFilters(filters));

        var result = await _client.Get<IEnumerable<ParticipationModel>>(endpoint);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Reading participation {id} failed: {string.Join(Environment.NewLine, result.Errors)}"
            );
        }

        var model = (result.Data ?? []).FirstOrDefault();
        return model?.MapToEntity();
    }
}
