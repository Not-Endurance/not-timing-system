using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Core;

namespace NoTiming.Application.VetGates;

/// <summary>The form contract the vet-gate form submits through, on its page and in the participation table.</summary>
public class VetGateFormService : IKrudFormService<VetGateFormModel>
{
    readonly IParticipationRepository _participations;

    public VetGateFormService(IParticipationRepository participations)
    {
        _participations = participations;
    }

    public Task Create(VetGateFormModel model)
    {
        throw new NotSupportedException("An exam is always recorded on an existing phase.");
    }

    public async Task Update(VetGateFormModel model)
    {
        await _participations.RecordVetGate(
            model.ParticipationId,
            model.Id ?? default,
            model.ToExam(),
            model.OriginalExam
        );
    }
}
