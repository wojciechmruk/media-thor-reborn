using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public interface IPlanRepository
{
    Task<IReadOnlyList<PlanItem>> GetPlanAsync(CancellationToken cancellationToken = default);
}
