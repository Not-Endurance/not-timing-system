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

    /// <summary>
    /// The current findings with one person's changes applied. A finding that they left as it was when they opened the exam
    /// keeps its current value, so two people can record different findings of the same exam.
    /// </summary>
    public static VetGateExamModel Merge(VetGateExamModel? original, VetGateExamModel edited, VetGateExamModel? current)
    {
        return new VetGateExamModel
        {
            HeartRate = Pick(original?.HeartRate, edited.HeartRate, current?.HeartRate),
            SecondHeartRate = Pick(original?.SecondHeartRate, edited.SecondHeartRate, current?.SecondHeartRate),
            HeartRateAfterTrot = Pick(
                original?.HeartRateAfterTrot,
                edited.HeartRateAfterTrot,
                current?.HeartRateAfterTrot
            ),
            MucousMembranes = Pick(original?.MucousMembranes, edited.MucousMembranes, current?.MucousMembranes),
            CapillaryRefill = Pick(original?.CapillaryRefill, edited.CapillaryRefill, current?.CapillaryRefill),
            SkinTurgor = Pick(original?.SkinTurgor, edited.SkinTurgor, current?.SkinTurgor),
            GutSounds = Pick(original?.GutSounds, edited.GutSounds, current?.GutSounds),
            GirthBackWithers = Pick(original?.GirthBackWithers, edited.GirthBackWithers, current?.GirthBackWithers),
            MuscleTone = Pick(original?.MuscleTone, edited.MuscleTone, current?.MuscleTone),
            Gait = Pick(original?.Gait, edited.Gait, current?.Gait),
            Remarks = Pick(original?.Remarks, edited.Remarks, current?.Remarks),
            ReinspectionHeartRate = Pick(
                original?.ReinspectionHeartRate,
                edited.ReinspectionHeartRate,
                current?.ReinspectionHeartRate
            ),
            Result = Pick(original?.Result, edited.Result, current?.Result),
            VetInitials = Pick(original?.VetInitials, edited.VetInitials, current?.VetInitials),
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
            heartRate: HeartRate,
            secondHeartRate: SecondHeartRate,
            heartRateAfterTrot: HeartRateAfterTrot,
            mucousMembranes: MucousMembranes,
            capillaryRefill: CapillaryRefill,
            skinTurgor: SkinTurgor,
            gutSounds: GutSounds,
            girthBackWithers: GirthBackWithers,
            muscleTone: MuscleTone,
            gait: Gait,
            remarks: Remarks,
            reinspectionHeartRate: ReinspectionHeartRate,
            result: Result,
            vetInitials: VetInitials
        );
    }

    static T? Pick<T>(T? original, T? edited, T? current)
    {
        return EqualityComparer<T?>.Default.Equals(original, edited) ? current : edited;
    }
}
