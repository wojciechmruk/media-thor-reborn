using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Core.Planning;

public sealed class Planner(
    IPlanRepository plan,
    ICalendarRepository calendar,
    IFolderNameRepository folderNames,
    IPlaceRepository places,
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
        var kept = await folderNames.GetKeptAsync(cancellationToken);
        files = AssignPlaces(
            files.Select(file => file with
            {
                Label = names.Resolve(file.Path),
                KeptFolder = KeptFolders.Find(file.Path, sourceRoot, kept),
            }).ToList(),
            new PlaceBook(await places.GetAsync(cancellationToken)));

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

    // A file without a position gets the place of the day, if there was only one that day.
    private static IReadOnlyList<PlanInput> AssignPlaces(IReadOnlyList<PlanInput> files, PlaceBook book)
    {
        var named = files
            .Select(file => file with { Place = file.Location is { } point ? book.Find(point)?.Name : null })
            .ToList();
        var placesOfDay = named
            .Where(file => file is { Place: not null, Date: not null })
            .GroupBy(file => file.Date!.Value.Date, file => file.Place)
            .Where(day => day.Distinct().Count() == 1)
            .ToDictionary(day => day.Key, day => day.First());

        return named
            .Select(file => file is { Location: null, Date: { } date }
                ? file with { Place = placesOfDay.GetValueOrDefault(date.Date) }
                : file)
            .ToList();
    }
}
