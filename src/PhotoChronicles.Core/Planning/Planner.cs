using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Planning;

public sealed class Planner(IPlanRepository repository) : IPlanner
{
    public async Task RebuildAsync(
        string sourceRoot,
        string? targetRoot,
        CancellationToken cancellationToken = default)
    {
        var files = await repository.GetInputsAsync(sourceRoot, cancellationToken);
        var decisions = PlanBuilder.Build(files, ExistsInTarget);
        await repository.SaveAsync(decisions, cancellationToken);

        bool ExistsInTarget(string relativePath)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return targetRoot is not null && Path.Exists(Path.Combine(targetRoot, relativePath));
        }
    }
}
