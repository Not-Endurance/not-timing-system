namespace NoTiming.Api.Application.Features.Access;

/// <summary>Reads who operates an event, from its setup and, once it has started, from its operators.</summary>
public interface IEventOperatorLookup
{
    Task<bool> IsOperator(int userId, int eventId);

    Task<bool> IsOperatorOfAny(int userId);
}
