using System.Globalization;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Planning;

/// <param name="Date">Corrected local date, or null when unknown.</param>
/// <param name="Sha256">Content hash; equal hashes mean identical files.</param>
/// <param name="CompanionOfId">The video this file belongs to; companions follow it.</param>
/// <param name="IsPreferred">Chosen by the user among identical files.</param>
/// <param name="Label">Name taken from the source folder.</param>
/// <param name="Place">Name of the place, used when there is no better name.</param>
/// <param name="KeptFolder">Source folder that goes to the target whole.</param>
public sealed record PlanInput(
    long Id,
    string FileName,
    DateTime? Date,
    string Sha256,
    string DeviceAlias = "",
    long? CompanionOfId = null,
    bool IsPreferred = false,
    string Path = "",
    FolderLabel? Label = null,
    GeoPoint? Location = null,
    string? Place = null,
    string? KeptFolder = null);

/// <param name="Label">Name of the source folder or place, when it was used instead of a calendar event.</param>
/// <param name="TargetPath">Relative to the target folder, with '/' separators; null for files left where they are.</param>
public sealed record PlanDecision(long Id, string? TargetPath, PlanStatus Status, long? EventId = null, string? Label = null);

public sealed record PlanRules(
    IReadOnlyCollection<CalendarEntry> Events,
    TargetLayout Layout,
    IReadOnlySet<string> ArchivedHashes,
    Func<string, bool> ExistsInTarget);

/// <summary>Decides where each file goes. Two files never get the same target path.</summary>
public sealed class PlanBuilder
{
    /// <summary>Folder for files without a date, to be checked by the user.</summary>
    public const string ReviewFolder = "_To_Review/";

    private readonly PlanRules _rules;
    private readonly Dictionary<long, PlanDecision> _decisions = [];

    // Windows and most external drives ignore letter case, so names differing only by case collide there.
    private readonly HashSet<string> _taken = new(StringComparer.OrdinalIgnoreCase);

    private readonly IReadOnlyDictionary<string, string> _keptTargets;

    private PlanBuilder(PlanRules rules, IReadOnlyDictionary<string, string> keptTargets) =>
        (_rules, _keptTargets) = (rules, keptTargets);

    public static IReadOnlyList<PlanDecision> Build(IReadOnlyCollection<PlanInput> files, PlanRules rules)
    {
        var builder = new PlanBuilder(rules, KeptFolders.FindTargets(files));
        var ids = files.Select(file => file.Id).ToHashSet();
        var companions = files.Where(IsAttached).ToLookup(file => file.CompanionOfId!.Value);
        var owners = files.Where(file => !IsAttached(file)).ToList();
        var kept = owners
            .GroupBy(file => file.Sha256)
            .Where(group => !rules.ArchivedHashes.Contains(group.Key))
            .Select(group => ChooseOriginal(group).Id)
            .ToHashSet();

        foreach (var file in owners)
        {
            IReadOnlyList<PlanInput> group = [file, .. companions[file.Id]];
            if (kept.Contains(file.Id))
            {
                builder.Place(group);
            }
            else
            {
                builder.Skip(group);
            }
        }

        return files.Select(file => builder._decisions[file.Id]).ToList();

        bool IsAttached(PlanInput file) => file.CompanionOfId is { } owner && ids.Contains(owner);
    }

    // The choice of the user comes first, then a copy from a kept folder or one with a meaningful name.
    // Copies usually have longer names: "IMG_1 (copy).jpg", "IMG_1(1).jpg".
    private static PlanInput ChooseOriginal(IEnumerable<PlanInput> identical) =>
        identical.MinBy(file => (
            file.IsPreferred ? 0 : 1,
            file.KeptFolder is not null ? 0 : 1,
            file.Label is { Name.Length: > 0 } ? 0 : 1,
            file.FileName.Length))!;

    private void Skip(IReadOnlyList<PlanInput> group)
    {
        foreach (var file in group)
        {
            _decisions[file.Id] = new PlanDecision(file.Id, null, PlanStatus.Duplicate);
        }
    }

    private void Place(IReadOnlyList<PlanInput> group)
    {
        var owner = group[0];
        if (owner.KeptFolder is { } kept && _keptTargets.TryGetValue(kept, out var keptTarget))
        {
            Save(group, keptTarget + KeptFolders.RelativeFolder(owner), (file, number) => AddNumber(file.FileName, number),
                PlanStatus.Ok, null, Path.GetFileName(kept));
            return;
        }

        var (match, label) = FindName(owner);
        var folder = Folder(owner, match?.Entry, label);

        var status = owner.Date is null ? PlanStatus.MissingDate
            : match is { IsAmbiguous: true } ? PlanStatus.MultipleLocationsInDay
            : PlanStatus.Ok;
        var name = label?.Name ?? (match is null && owner.Date is not null ? owner.Place : null);
        Save(group, folder, (file, number) => FileName(file, owner, number), status, match?.Entry.Id, name);
    }

    private void Save(
        IReadOnlyList<PlanInput> group, string folder, Func<PlanInput, int, string> fileName,
        PlanStatus status, long? eventId, string? label)
    {
        // A video and its companions get the same suffix, otherwise they would no longer match by name.
        var number = 1;
        while (group.Any(file => IsTaken(folder + fileName(file, number))))
        {
            number++;
        }

        if (status == PlanStatus.Ok && number > 1)
        {
            status = PlanStatus.Conflict;
        }

        foreach (var file in group)
        {
            var target = folder + fileName(file, number);
            _taken.Add(target);
            _decisions[file.Id] = new PlanDecision(file.Id, target, status, eventId, label);
        }
    }

    // A name entered for the folder wins, then the calendar, then the folder name itself.
    // The place comes last.
    private (EventMatch? Match, FolderLabel? Label) FindName(PlanInput file)
    {
        if (file.Date is not { } date)
        {
            return (null, null);
        }

        var label = file.Label is { Name.Length: > 0 } named ? named : null;
        if (label is { IsManual: true })
        {
            return (null, label);
        }

        var match = CalendarResolver.Resolve(date, _rules.Events);
        return (match, match is null ? label : null);
    }

    private bool IsTaken(string target) => _taken.Contains(target) || _rules.ExistsInTarget(target);

    private string Folder(PlanInput file, CalendarEntry? entry, FolderLabel? label)
    {
        if (file.Date is not { } date)
        {
            return ReviewFolder;
        }

        var day = DateOnly.FromDateTime(date);
        var folder = entry is not null ? EventNaming.Folder(entry)
            : label is null ? EventNaming.Folder(day, day, file.Place ?? string.Empty)
            : label is { FirstDay: { } first, LastDay: { } last } && first <= day && day <= last
                ? EventNaming.Folder(first, last, label.Name)
            : EventNaming.Folder(day, day, label.Name);
        var device = EventNaming.FolderText(file.DeviceAlias);
        return _rules.Layout == TargetLayout.DeviceSubfolders && device.Length > 0 ? $"{folder}{device}/" : folder;
    }

    private string FileName(PlanInput file, PlanInput owner, int number)
    {
        if (_rules.Layout != TargetLayout.SingleFolder || owner.Date is not { } date)
        {
            return AddNumber(file.FileName, number);
        }

        var device = EventNaming.FolderText(owner.DeviceAlias);
        var name = date.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + (device.Length > 0 ? $"_{device}" : "");
        return AddNumber(name + Path.GetExtension(file.FileName), number);
    }

    private static string AddNumber(string fileName, int number) =>
        number == 1
            ? fileName
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{Path.GetFileNameWithoutExtension(fileName)}_{number}{Path.GetExtension(fileName)}");
}
