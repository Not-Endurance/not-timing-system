namespace NoTiming.Application.Contracts.Core.Models;

/// <summary>
/// Points to a participation. Only <see cref="ParticipationId"/> is stored. The API fills <see cref="Participation"/> with the
/// current participation when the document is read, so clients always receive the whole participation.
/// </summary>
public interface IParticipationReference
{
    int ParticipationId { get; set; }

    ParticipationModel Participation { get; set; }
}
