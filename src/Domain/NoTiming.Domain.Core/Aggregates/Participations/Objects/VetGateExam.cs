using NC.Domain.Exceptions;

namespace NoTiming.Domain.Core.Aggregates.Participations.Objects;

/// <summary>
/// What the vet found at one gate, as the FEI vet card lists it. Every finding is optional, so an exam can be saved while
/// it goes on. Once it has a result it also needs a heart rate and the vet's initials.
/// </summary>
public sealed record VetGateExam
{
    public const int MIN_HEART_RATE = 20;
    public const int MAX_HEART_RATE = 250;
    public const int MIN_SECONDS = 1;
    public const int MAX_SECONDS = 4;

    public VetGateExam(
        int? heartRate = null,
        int? secondHeartRate = null,
        int? heartRateAfterTrot = null,
        VetGateScore? mucousMembranes = null,
        int? capillaryRefill = null,
        int? skinTurgor = null,
        VetGateScore? gutSounds = null,
        VetGateScore? girthBackWithers = null,
        VetGateScore? muscleTone = null,
        VetGateScore? gait = null,
        string? remarks = null,
        int? reinspectionHeartRate = null,
        VetGateResult? result = null,
        string? vetInitials = null
    )
    {
        HeartRate = GuardHeartRate(nameof(HeartRate), heartRate);
        SecondHeartRate = GuardHeartRate(nameof(SecondHeartRate), secondHeartRate);
        HeartRateAfterTrot = GuardHeartRate(nameof(HeartRateAfterTrot), heartRateAfterTrot);
        MucousMembranes = GuardScore(nameof(MucousMembranes), mucousMembranes, VetGateScore.D);
        CapillaryRefill = GuardRange(nameof(CapillaryRefill), capillaryRefill, MIN_SECONDS, MAX_SECONDS);
        SkinTurgor = GuardRange(nameof(SkinTurgor), skinTurgor, MIN_SECONDS, MAX_SECONDS);
        GutSounds = GuardScore(nameof(GutSounds), gutSounds, VetGateScore.D);
        GirthBackWithers = GuardScore(nameof(GirthBackWithers), girthBackWithers, VetGateScore.C);
        MuscleTone = GuardScore(nameof(MuscleTone), muscleTone, VetGateScore.C);
        Gait = GuardScore(nameof(Gait), gait, VetGateScore.C);
        Remarks = Normalize(remarks);
        ReinspectionHeartRate = GuardHeartRate(nameof(ReinspectionHeartRate), reinspectionHeartRate);
        Result = GuardResult(nameof(Result), result);
        VetInitials = Normalize(vetInitials);

        if (Result == null)
        {
            return;
        }
        if (HeartRate == null)
        {
            throw new DomainPropertyException(nameof(HeartRate), Required_for_a_vet_gate_result_string);
        }
        if (VetInitials == null)
        {
            throw new DomainPropertyException(nameof(VetInitials), Required_for_a_vet_gate_result_string);
        }
    }

    public int? HeartRate { get; }
    public int? SecondHeartRate { get; }
    public int? HeartRateAfterTrot { get; }
    public VetGateScore? MucousMembranes { get; }
    public int? CapillaryRefill { get; }
    public int? SkinTurgor { get; }
    public VetGateScore? GutSounds { get; }
    public VetGateScore? GirthBackWithers { get; }
    public VetGateScore? MuscleTone { get; }
    public VetGateScore? Gait { get; }
    public string? Remarks { get; }
    public int? ReinspectionHeartRate { get; }
    public VetGateResult? Result { get; }
    public string? VetInitials { get; }

    /// <summary>How much the heart rate changed from the last presentation to after the trot. Below zero it fell.</summary>
    public int? CardiacRecovery => HeartRateAfterTrot - (SecondHeartRate ?? HeartRate);

    public bool IsFailed => Result == VetGateResult.Fail;
    public bool IsEmpty => this == new VetGateExam();

    static int? GuardHeartRate(string property, int? value)
    {
        return GuardRange(property, value, MIN_HEART_RATE, MAX_HEART_RATE);
    }

    static int? GuardRange(string property, int? value, int min, int max)
    {
        return value < min || value > max
            ? throw new DomainPropertyException(property, Must_be_between__and__string, min, max)
            : value;
    }

    static VetGateScore? GuardScore(string property, VetGateScore? value, VetGateScore lowest)
    {
        return value < VetGateScore.A || value > lowest
            ? throw new DomainPropertyException(property, Must_be_between__and__string, VetGateScore.A, lowest)
            : value;
    }

    static VetGateResult? GuardResult(string property, VetGateResult? value)
    {
        return value is null or VetGateResult.Pass or VetGateResult.Fail
            ? value
            : throw new DomainPropertyException(property, Must_be__or__string, Pass_string, Fail_string);
    }

    static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
