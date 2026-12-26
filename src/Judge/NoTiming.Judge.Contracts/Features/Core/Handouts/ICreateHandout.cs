using NoTiming.Domain.Core.Aggregates.Participations.Entities;

namespace NoTiming.Judge.Contracts.Features.Core.Handouts;

public interface ICreateHandout
{
    /// <summary>Returns false, and creates nothing, when the participation already has a handout.</summary>
    Task<bool> Create(int number);
    Task<IEnumerable<Combination>> GetCombinations();
}
