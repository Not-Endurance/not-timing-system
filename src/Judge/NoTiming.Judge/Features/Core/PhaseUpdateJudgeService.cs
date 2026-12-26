using NC.Injection;
using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Core;

namespace NoTiming.Judge.Features.Core;

/// <summary>
/// The form contract the phase update dialog submits through. It only forwards the update to the participation repository.
/// </summary>
public class PhaseUpdateJudgeService : IKrudFormService<PhaseUpdateModel>, IScoped
{
    readonly IParticipationRepository _participations;

    public PhaseUpdateJudgeService(IParticipationRepository participations)
    {
        _participations = participations;
    }

    public Task Create(PhaseUpdateModel item)
    {
        throw new NotImplementedException();
    }

    public async Task Update(PhaseUpdateModel model)
    {
        await _participations.UpdatePhase(model);
    }
}
