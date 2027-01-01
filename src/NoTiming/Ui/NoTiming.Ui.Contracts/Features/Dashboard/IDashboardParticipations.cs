using NC.Application.Behinds.Adapters;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Ui.Contracts.Features.Dashboard;

public interface IDashboardParticipations : IStatefulService
{
    IReadOnlyList<Participation> Participations { get; }
}
