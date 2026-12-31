using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Abstractions;

public interface IPlanRepository
{
    /// <summary>Returns planned photos and videos located under the source folder.</summary>
    Task<IReadOnlyList<PlanItem>> GetPlanAsync(string sourceRoot, CancellationToken cancellationToken = default);

    /// <summary>Returns readable files under the source folder, companions included.</summary>
    Task<IReadOnlyList<PlanInput>> GetInputsAsync(string sourceRoot, CancellationToken cancellationToken = default);

    /// <summary>Returns content hashes of known files that really exist under the target folder.</summary>
    Task<IReadOnlySet<string>> GetArchivedHashesAsync(string targetRoot, CancellationToken cancellationToken = default);

    Task SaveAsync(IReadOnlyCollection<PlanDecision> decisions, CancellationToken cancellationToken = default);

    Task SetIncludedAsync(IReadOnlyCollection<long> fileIds, bool isIncluded, CancellationToken cancellationToken = default);

    /// <summary>Makes this file the one kept among identical files.</summary>
    Task SetPreferredAsync(long fileId, CancellationToken cancellationToken = default);

    /// <summary>Returns every date found for the file.</summary>
    Task<IReadOnlyList<DateCandidate>> GetDatesAsync(long fileId, CancellationToken cancellationToken = default);

    /// <summary>Stores the chosen date. A date with the source Manual is kept by later scans.</summary>
    Task SetDateAsync(long fileId, DateCandidate? date, CancellationToken cancellationToken = default);
}
