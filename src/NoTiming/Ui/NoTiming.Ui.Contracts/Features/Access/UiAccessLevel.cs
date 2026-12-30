namespace NoTiming.Ui.Contracts.Features.Access;

public enum UiAccessLevel
{
    Unknown = 0,
    Participant = 1,
    Official = 2,

    /// <summary>Records vet-gate exams and sends no snapshots.</summary>
    VeterinaryWriter = 3,
}
