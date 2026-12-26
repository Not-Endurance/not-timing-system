using Microsoft.AspNetCore.SignalR;
using NC.Application.RealtimeChange;
using NC.Application.RPC.Changes;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.EventBus.Features.Judge;
using NoTiming.EventBus.Features.Witness;

namespace NoTiming.EventBus.Outbox;

/// <summary>
/// Sends a participation change to every Judge and Ui connected to the event. It sends to the procedure the realtime client
/// registers for participations, so the server and the clients share one name.
/// </summary>
internal sealed class ParticipationChangedPublisher
{
    readonly IHubContext<JudgeRpcHub> _judges;
    readonly IHubContext<WitnessRpcHub> _witnesses;

    public ParticipationChangedPublisher(IHubContext<JudgeRpcHub> judges, IHubContext<WitnessRpcHub> witnesses)
    {
        _judges = judges;
        _witnesses = witnesses;
    }

    public Task Publish(int eventId, ChangeNotice notice)
    {
        var group = eventId.ToString();
        var procedure = RealtimeChangeClient.GetProcedureNameFor<Participation>();
        return Task.WhenAll(
            _judges.Clients.Group(group).SendAsync(procedure, notice),
            _witnesses.Clients.Group(group).SendAsync(procedure, notice)
        );
    }
}
