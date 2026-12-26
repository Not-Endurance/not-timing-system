using NC.Application.HTTP;
using NC.Application.RealtimeChange;
using NC.Storage.REST;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Storage.Core.Repositories;

public class ParticipationApiRepository : ApiRepository<Participation, ParticipationModel>
{
    public ParticipationApiRepository(NHttpClient client, ChangeListener<Participation>? changes = null)
        : base("participations", client, changes: changes) { }
}
