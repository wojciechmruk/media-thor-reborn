using System.Globalization;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Planning;

/// <param name="Date">Corrected local date, or null when unknown.</param>
/// <param name="CompanionOfId">The video this file belongs to; companions follow it.</param>
public sealed record PlanInput(long Id, string FileName, DateTime? Date, long? CompanionOfId = null);

/// <param name="TargetPath">Relative to the target folder, with '/' separators.</param>
public sealed record PlanDecision(long Id, string TargetPath, PlanStatus Status);

/// <summary>Decides where each file goes. Two files never get the same target path.</summary>
public static class PlanBuilder
{
    /// <summary>Folder for files without a date, to be checked by the user.</summary>
    public const string ReviewFolder = "_Do_Weryfikacji/";

    /// <param name="existsInTarget">Tells whether a relative path is already taken on disk.</param>
    public static IReadOnlyList<PlanDecision> Build(
        IReadOnlyCollection<PlanInput> files,
        Func<string, bool> existsInTarget)
    {
        // Windows and most external drives ignore letter case, so names differing only by case collide there.
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var decisions = new Dictionary<long, PlanDecision>();
        var ids = files.Select(file => file.Id).ToHashSet();
        var companions = files
            .Where(file => file.CompanionOfId is { } owner && ids.Contains(owner))
            .ToLookup(file => file.CompanionOfId!.Value);

        foreach (var file in files.Where(file => file.CompanionOfId is not { } owner || !ids.Contains(owner)))
        {
            Place([file, .. companions[file.Id]], FolderFor(file.Date), file.Date is null);
        }

        return files.Select(file => decisions[file.Id]).ToList();

        // A video and its companions get the same suffix, otherwise they would no longer match by name.
        void Place(IReadOnlyList<PlanInput> group, string folder, bool isDateMissing)
        {
            var number = 1;
            while (group.Select(file => Target(folder, file.FileName, number)).Any(IsTaken))
            {
                number++;
            }

            var status = isDateMissing ? PlanStatus.MissingDate : number > 1 ? PlanStatus.Conflict : PlanStatus.Ok;
            foreach (var file in group)
            {
                var target = Target(folder, file.FileName, number);
                taken.Add(target);
                decisions[file.Id] = new PlanDecision(file.Id, target, status);
            }
        }

        bool IsTaken(string target) => taken.Contains(target) || existsInTarget(target);
    }

    private static string FolderFor(DateTime? date) => date is { } day
        ? string.Create(CultureInfo.InvariantCulture, $"{day:yyyy}/{day:MM}/{day:yyyy-MM-dd}/")
        : ReviewFolder;

    private static string Target(string folder, string fileName, int number) => number == 1
        ? folder + fileName
        : string.Create(
            CultureInfo.InvariantCulture,
            $"{folder}{Path.GetFileNameWithoutExtension(fileName)}_{number}{Path.GetExtension(fileName)}");
}
