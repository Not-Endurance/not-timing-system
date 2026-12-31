using NC.Krud.Models;
using NoTiming.Application.Contracts.Core.Models;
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

    /// <summary>The exam that the form was opened or refreshed with, which tells what was changed here.</summary>
    public VetGateExam? OriginalExam => Phase?.VetGate;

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
        return ReadFindings().MapToEntity();
    }

    /// <summary>
    /// Takes the current state of the same phase, with what other people saved. The findings that were changed here and not
    /// saved yet are kept.
    /// </summary>
    public void Refresh(Phase phase)
    {
        // Every render refreshes, so without news the fields are left alone, with the text as it is being typed.
        if (phase.VetGate != OriginalExam)
        {
            var current = ToModel(phase.VetGate);
            ShowFindings(VetGateExamModel.Merge(ToModel(OriginalExam), ReadFindings(), current));
        }

        Phase = phase;
    }

    public override void MapFrom(Phase entity)
    {
        Id = entity.Id;
        Phase = entity;
        ShowFindings(ToModel(entity.VetGate) ?? new VetGateExamModel());
    }

    static VetGateExamModel? ToModel(VetGateExam? exam)
    {
        return exam == null ? null : VetGateExamModel.MapFrom(exam);
    }

    static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    VetGateExamModel ReadFindings()
    {
        return new VetGateExamModel
        {
            HeartRate = HeartRate,
            SecondHeartRate = SecondHeartRate,
            HeartRateAfterTrot = HeartRateAfterTrot,
            MucousMembranes = MucousMembranes,
            CapillaryRefill = CapillaryRefill,
            SkinTurgor = SkinTurgor,
            GutSounds = GutSounds,
            GirthBackWithers = GirthBackWithers,
            MuscleTone = MuscleTone,
            Gait = Gait,
            Remarks = Normalize(Remarks),
            ReinspectionHeartRate = ReinspectionHeartRate,
            Result = Result,
            VetInitials = Normalize(VetInitials),
        };
    }

    void ShowFindings(VetGateExamModel findings)
    {
        HeartRate = findings.HeartRate;
        SecondHeartRate = findings.SecondHeartRate;
        HeartRateAfterTrot = findings.HeartRateAfterTrot;
        MucousMembranes = findings.MucousMembranes;
        CapillaryRefill = findings.CapillaryRefill;
        SkinTurgor = findings.SkinTurgor;
        GutSounds = findings.GutSounds;
        GirthBackWithers = findings.GirthBackWithers;
        MuscleTone = findings.MuscleTone;
        Gait = findings.Gait;
        Remarks = findings.Remarks;
        ReinspectionHeartRate = findings.ReinspectionHeartRate;
        Result = findings.Result;
        VetInitials = findings.VetInitials;
    }
}
