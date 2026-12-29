using System.Globalization;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Planning;

/// <param name="Date">Corrected local date, or null when unknown.</param>
/// <param name="Sha256">Content hash; equal hashes mean identical files.</param>
/// <param name="CompanionOfId">The video this file belongs to; companions follow it.</param>
/// <param name="IsPreferred">Chosen by the user among identical files.</param>
public sealed record PlanInput(
    long Id,
    string FileName,
    DateTime? Date,
    string Sha256,
    string DeviceAlias = "",
    long? CompanionOfId = null,
    bool IsPreferred = false);

/// <param name="TargetPath">Relative to the target folder, with '/' separators; null for files left where they are.</param>
public sealed record PlanDecision(long Id, string? TargetPath, PlanStatus Status, long? EventId = null);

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

    private PlanBuilder(PlanRules rules) => _rules = rules;

    public static IReadOnlyList<PlanDecision> Build(IReadOnlyCollection<PlanInput> files, PlanRules rules)
    {
        var builder = new PlanBuilder(rules);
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

    // The choice of the user comes first. Copies usually have longer names: "IMG_1 (copy).jpg", "IMG_1(1).jpg".
    private static PlanInput ChooseOriginal(IEnumerable<PlanInput> identical) =>
        identical.MinBy(file => (file.IsPreferred ? 0 : 1, file.FileName.Length))!;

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
        var match = owner.Date is { } date ? CalendarResolver.Resolve(date, _rules.Events) : null;
        var folder = Folder(owner, match?.Entry);

        // A video and its companions get the same suffix, otherwise they would no longer match by name.
        var number = 1;
        while (group.Any(file => IsTaken(folder + FileName(file, owner, number))))
        {
            number++;
        }

        var status = owner.Date is null ? PlanStatus.MissingDate
            : match is { IsAmbiguous: true } ? PlanStatus.MultipleLocationsInDay
            : number > 1 ? PlanStatus.Conflict
            : PlanStatus.Ok;
        foreach (var file in group)
        {
            var target = folder + FileName(file, owner, number);
            _taken.Add(target);
            _decisions[file.Id] = new PlanDecision(file.Id, target, status, match?.Entry.Id);
        }
    }

    private bool IsTaken(string target) => _taken.Contains(target) || _rules.ExistsInTarget(target);

    private string Folder(PlanInput file, CalendarEntry? entry)
    {
        if (file.Date is not { } day)
        {
            return ReviewFolder;
        }

        var folder = entry is not null
            ? EventNaming.Folder(entry)
            : string.Create(CultureInfo.InvariantCulture, $"{day:yyyy}/{day:MM}/{day:yyyy-MM-dd}/");
        var device = EventNaming.FolderText(file.DeviceAlias);
        return _rules.Layout == TargetLayout.DeviceSubfolders && device.Length > 0 ? $"{folder}{device}/" : folder;
    }

    private string FileName(PlanInput file, PlanInput owner, int number)
    {
        var name = Path.GetFileNameWithoutExtension(file.FileName);
        if (_rules.Layout == TargetLayout.SingleFolder && owner.Date is { } date)
        {
            var device = EventNaming.FolderText(owner.DeviceAlias);
            name = date.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + (device.Length > 0 ? $"_{device}" : "");
        }

        var suffix = number == 1 ? "" : string.Create(CultureInfo.InvariantCulture, $"_{number}");
        return name + suffix + Path.GetExtension(file.FileName);
    }
}
