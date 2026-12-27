using NC.Application.Behinds.Adapters;
using NC.Injection;
using NoTiming.Domain.Core.Objects.Documents;

namespace NoTiming.Judge.Contracts.Features.Core.Handouts;

public interface IHandoutsService : IStatefulService, IScoped
{
    IReadOnlyList<ResultsDocument> Documents { get; }

    /// <summary>Makes the next load read the handouts again.</summary>
    void ResetHasLoaded();

    /// <summary>Reads the handouts again. Throws when the read fails, so that outdated handouts are not printed.</summary>
    Task Reload();
    Task Delete(IEnumerable<ResultsDocument> documents);
}
