using NoTiming.Application.Contracts.Setup.Models;

namespace NoTiming.Api.Application.Features.Access;

/// <summary>
/// Leaves the linked user accounts out of what a caller reads, because an account carries its email address. The rest of the
/// data stays. The models are changed in place, so pass only what is about to be returned.
/// </summary>
public static class LinkedUsers
{
    public static AthleteModel LeaveOut(AthleteModel athlete)
    {
        athlete.User = null;
        return athlete;
    }

    public static ConfigureEventModel LeaveOut(ConfigureEventModel configureEvent)
    {
        // An operator is nothing but a linked user, so without the user there is no operator to show.
        configureEvent.Operators = [];
        configureEvent.Officials =
        [
            .. (configureEvent.Officials ?? []).Select(x => new OfficialModel
            {
                DomainVersion = x.DomainVersion,
                Id = x.Id,
                Name = x.Name,
                NameEnglish = x.NameEnglish,
                Role = x.Role,
            }),
        ];

        var participants = (configureEvent.Competitions ?? [])
            .SelectMany(x => x.Participations ?? [])
            .Select(x => x.Combination);
        foreach (var combination in participants.Concat(configureEvent.Combinations ?? []))
        {
            LeaveOut(combination.Athlete);
        }

        return configureEvent;
    }
}
