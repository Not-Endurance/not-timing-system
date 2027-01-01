namespace NoTiming.Application.Contracts.Core.Models;

public class SnapshotOutcomeModel
{
    public ParticipationModel[] Applied { get; set; } = [];
    public SnapshotEntryOutcome[] Entries { get; set; } = [];
}
