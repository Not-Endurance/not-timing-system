using NC.Application.CRUD.Ports;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core;

/// <summary>
/// The participations of every event, not only the selected one. Use it only where a read must cross events, such as
/// past events. Everything about the selected event takes <see cref="IRepository{T}"/>, which is scoped to that event.
/// </summary>
public interface IUnscopedParticipationRepository : IRepository<Participation> { }
