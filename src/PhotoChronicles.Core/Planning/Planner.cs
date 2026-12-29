using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Planning;

public sealed class Planner(
    IPlanRepository plan,
    ICalendarRepository calendar,
    IDeviceRepository devices,
    ISettingsRepository settings) : IPlanner
{
    public async Task RebuildAsync(
        string sourceRoot,
        string? targetRoot,
        CancellationToken cancellationToken = default)
    {
        // Devices come first, because their clock offset changes dates and so the matching events.
        await devices.AssignFilesAsync(cancellationToken);

        var files = await plan.GetInputsAsync(sourceRoot, cancellationToken);
        var archived = targetRoot is null ? new HashSet<string>() : await plan.GetArchivedHashesAsync(targetRoot, cancellationToken);
        var rules = new PlanRules(
            await calendar.GetEntriesAsync(DateOnly.MinValue, DateOnly.MaxValue, cancellationToken),
            await settings.GetLayoutAsync(cancellationToken),
            archived,
            ExistsInTarget);

        await plan.SaveAsync(PlanBuilder.Build(files, rules), cancellationToken);

        bool ExistsInTarget(string relativePath)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return targetRoot is not null && Path.Exists(Path.Combine(targetRoot, relativePath));
        }
    }
}
