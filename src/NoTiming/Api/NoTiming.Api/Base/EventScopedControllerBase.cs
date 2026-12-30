using Microsoft.AspNetCore.Mvc;
using NC.Storage.Mongo;
using NC.Structures;
using NoTiming.Api.Application.Features.Access;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Api.Base;

/// <summary>
/// Items that belong to an event. Only someone who may operate the event writes them. The repositories match an item by both its
/// id and its event, so checking the event that the item names is enough: an item of another event is not found.
/// </summary>
public abstract class EventScopedControllerBase<T> : CrudControllerBase<T>
    where T : class, IEventScoped, IIdentifiable
{
    readonly IEventAccess _access;

    protected EventScopedControllerBase(
        IFunctionLogger<EventScopedControllerBase<T>> logger,
        IMongoRepository<T> repository,
        ITelemetryService telemetry,
        IEventAccess access
    )
        : base(logger, repository, telemetry)
    {
        _access = access;
    }

    protected override async Task<bool> CanWrite(IReadOnlyCollection<T> items)
    {
        foreach (var eventId in items.Select(x => x.EventId).Distinct())
        {
            if (!await _access.CanOperate(User, eventId))
            {
                return false;
            }
        }

        return true;
    }

    protected override async Task<IActionResult> DeleteCore(int id)
    {
        var item = await Repository.Read(id);
        if (item == null)
        {
            return Ok();
        }

        return await CanWrite([item]) ? await base.DeleteCore(id) : Forbidden();
    }
}
