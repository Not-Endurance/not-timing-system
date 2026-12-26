using NC.Application.HTTP;
using NC.Application.RealtimeChange;
using NC.Storage.REST;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Storage.Core.Repositories;

/// <summary>
/// The participations of every event over the REST endpoint. The event-scoped repository is the default; use this one
/// only where a read must cross events.
/// </summary>
public class ParticipationUnscopedApiRepository
    : ApiRepository<Participation, ParticipationModel>,
        IUnscopedParticipationRepository
{
    public ParticipationUnscopedApiRepository(NHttpClient client, ChangeListener<Participation>? changes = null)
        : base("participations", client, changes: changes) { }
}
