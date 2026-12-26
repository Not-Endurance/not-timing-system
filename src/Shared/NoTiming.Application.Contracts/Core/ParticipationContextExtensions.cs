using NC.Exceptions;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core;

public static class ParticipationContextExtensions
{
    /// <summary>The selected participation. A command needs one, so this throws when nothing is selected.</summary>
    public static Participation RequireSelected(this IParticipationContext context)
    {
        return GuardHelper.ThrowIfDefault(context.Selected);
    }
}
