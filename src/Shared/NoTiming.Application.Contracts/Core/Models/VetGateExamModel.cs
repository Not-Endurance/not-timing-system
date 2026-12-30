using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Contracts.Core.Models;

public class VetGateExamModel
{
    public static VetGateExamModel MapFrom(VetGateExam exam)
    {
        return new VetGateExamModel
        {
            HeartRate = exam.HeartRate,
            SecondHeartRate = exam.SecondHeartRate,
            HeartRateAfterTrot = exam.HeartRateAfterTrot,
            MucousMembranes = exam.MucousMembranes,
            CapillaryRefill = exam.CapillaryRefill,
            SkinTurgor = exam.SkinTurgor,
            GutSounds = exam.GutSounds,
            GirthBackWithers = exam.GirthBackWithers,
            MuscleTone = exam.MuscleTone,
            Gait = exam.Gait,
            Remarks = exam.Remarks,
            ReinspectionHeartRate = exam.ReinspectionHeartRate,
            Result = exam.Result,
            VetInitials = exam.VetInitials,
        };
    }

    public int? HeartRate { get; init; }
    public int? SecondHeartRate { get; init; }
    public int? HeartRateAfterTrot { get; init; }
    public VetGateScore? MucousMembranes { get; init; }
    public int? CapillaryRefill { get; init; }
    public int? SkinTurgor { get; init; }
    public VetGateScore? GutSounds { get; init; }
    public VetGateScore? GirthBackWithers { get; init; }
    public VetGateScore? MuscleTone { get; init; }
    public VetGateScore? Gait { get; init; }
    public string? Remarks { get; init; }
    public int? ReinspectionHeartRate { get; init; }
    public VetGateResult? Result { get; init; }
    public string? VetInitials { get; init; }

    public VetGateExam MapToEntity()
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
}
