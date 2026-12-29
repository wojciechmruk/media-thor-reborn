using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Calendar;

namespace PhotoChronicles.Core.Planning;

public sealed class Planner(
    IPlanRepository plan,
    ICalendarRepository calendar,
    IFolderNameRepository folderNames,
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
        var names = new FolderNameResolver(
            sourceRoot,
            await folderNames.GetAsync(cancellationToken),
            files.Select(file => file.DeviceAlias).Distinct());
        files = files.Select(file => file with { Label = names.Resolve(file.Path) }).ToList();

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
