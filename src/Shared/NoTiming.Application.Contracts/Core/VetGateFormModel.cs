using NC.Krud.Models;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Contracts.Core;

/// <summary>The vet's findings at one phase while they are being entered. The phase itself is only shown.</summary>
public record VetGateFormModel : KrudFormModel<Phase>
{
    public VetGateFormModel() { }

    public VetGateFormModel(int participationId, Phase phase)
    {
        ParticipationId = participationId;
        MapFrom(phase);
    }

    public int ParticipationId { get; }
    public Phase? Phase { get; private set; }

    public int? HeartRate { get; set; }
    public int? SecondHeartRate { get; set; }
    public int? HeartRateAfterTrot { get; set; }
    public VetGateScore? MucousMembranes { get; set; }
    public int? CapillaryRefill { get; set; }
    public int? SkinTurgor { get; set; }
    public VetGateScore? GutSounds { get; set; }
    public VetGateScore? GirthBackWithers { get; set; }
    public VetGateScore? MuscleTone { get; set; }
    public VetGateScore? Gait { get; set; }
    public string? Remarks { get; set; }
    public int? ReinspectionHeartRate { get; set; }
    public VetGateResult? Result { get; set; }
    public string? VetInitials { get; set; }

    protected override Phase MapTo()
    {
        throw new NotImplementedException();
    }

    /// <summary>The entered findings. A finding that isn't allowed throws and names its field.</summary>
    public VetGateExam ToExam()
    {
        return new VetGateExam(
            HeartRate,
            SecondHeartRate,
            HeartRateAfterTrot,
            MucousMembranes,
            CapillaryRefill,
            SkinTurgor,
            GutSounds,
            GirthBackWithers,
            MuscleTone,
            Gait,
            Remarks,
            ReinspectionHeartRate,
            Result,
            VetInitials
        );
    }

    /// <summary>
    /// Takes the current state of the same phase. Findings that were entered and not saved yet are kept; otherwise the
    /// ones another person saved are shown.
    /// </summary>
    public void Refresh(Phase phase)
    {
        if (HasUnsavedFindings())
        {
            Phase = phase;
            return;
        }

        MapFrom(phase);
    }

    public override void MapFrom(Phase entity)
    {
        Id = entity.Id;
        Phase = entity;
        var exam = entity.VetGate;
        HeartRate = exam?.HeartRate;
        SecondHeartRate = exam?.SecondHeartRate;
        HeartRateAfterTrot = exam?.HeartRateAfterTrot;
        MucousMembranes = exam?.MucousMembranes;
        CapillaryRefill = exam?.CapillaryRefill;
        SkinTurgor = exam?.SkinTurgor;
        GutSounds = exam?.GutSounds;
        GirthBackWithers = exam?.GirthBackWithers;
        MuscleTone = exam?.MuscleTone;
        Gait = exam?.Gait;
        Remarks = exam?.Remarks;
        ReinspectionHeartRate = exam?.ReinspectionHeartRate;
        Result = exam?.Result;
        VetInitials = exam?.VetInitials;
    }

    bool HasUnsavedFindings()
    {
        // Compared with a form of the phase as it was, because entered findings aren't always a valid exam.
        return Phase != null && this != new VetGateFormModel(ParticipationId, Phase);
    }
}
