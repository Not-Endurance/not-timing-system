using NC.Application.HTTP;
using NC.Exceptions;
using NC.Storage.REST;
using NC.Structures;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Core;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Storage.Core.Repositories;

public class EventInformationApiRepository
    : ApiRepository<EventInformation, EventInformationModel>,
        IEventInformationRepository
{
    readonly INoTimingSocketContext _socketContext;

    public EventInformationApiRepository(NHttpClient client, INoTimingSocketContext socketContext)
        : base("event", client)
    {
        _socketContext = socketContext;
    }

    public async Task<IEnumerable<EventInformation>> ReadActive()
    {
        var models = await HandleRequest<IEnumerable<EventInformationModel>>(Client.Get($"{Endpoint}/active")) ?? [];
        return models.Select(x => MapEntity(x)!);
    }

    public async Task<IEnumerable<EventInformation>> ReadPast()
    {
        var models = await HandleRequest<IEnumerable<EventInformationModel>>(Client.Get($"{Endpoint}/past")) ?? [];
        return models.Select(x => MapEntity(x)!);
    }

    public async Task<EventInformation> Start(int configureEventId)
    {
        var model = await HandleRequest<EventInformationModel>(
            Client.Post($"{Endpoint}/{configureEventId}/start", new StartEventInformationRequest())
        );

        var eventInformation = MapEntity(model);
        return eventInformation ?? throw GuardHelper.Exception("Event information start returned no event payload.");
    }

    public async Task Deactivate()
    {
        var eventId = _socketContext.Event?.Id;
        if (eventId == null)
        {
            return;
        }

        (
            await Client.Post($"{Endpoint}/{eventId.Value}/deactivate", new DeactivateEventInformationRequest())
        ).EnsureSuccess();
    }

    /// <summary>
    /// Permanently resets the currently selected event information in NoTiming.
    /// </summary>
    /// <remarks>
    /// This deletes the active event root together with its event-scoped Core child documents, which removes the
    /// event from the active-event reads used by Home and startup reconnect logic.
    /// </remarks>
    public async Task Reset()
    {
        var eventId = _socketContext.Event?.Id;
        if (eventId == null)
        {
            return;
        }

        (await Client.Delete($"{Endpoint}/{eventId.Value}/reset")).EnsureSuccess();
    }

    sealed class StartEventInformationRequest { }

    sealed class DeactivateEventInformationRequest { }
}
