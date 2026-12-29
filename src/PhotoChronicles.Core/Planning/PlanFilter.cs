using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Planning;

public enum PlanFilter
{
    All,
    Ok,
    MultipleLocationsInDay,
    MissingDate,
    Duplicates,
}

public static class PlanFilterRules
{
    public static bool Matches(PlanFilter filter, PlanItem item) => filter switch
    {
        PlanFilter.All => true,
        PlanFilter.Ok => item.Status == PlanStatus.Ok,
        PlanFilter.MultipleLocationsInDay => item.Status == PlanStatus.MultipleLocationsInDay,
        PlanFilter.MissingDate => item.Status == PlanStatus.MissingDate,
        PlanFilter.Duplicates => item.Status is PlanStatus.Duplicate or PlanStatus.Conflict,
        _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, null),
    };

    public static IReadOnlyList<PlanItem> Apply(PlanFilter filter, IEnumerable<PlanItem> items) =>
        items.Where(item => Matches(filter, item)).ToList();

    /// <summary>Liczba plików pasujących do filtra; używana przy chipach statusów.</summary>
    public static int Count(PlanFilter filter, IEnumerable<PlanItem> items) =>
        items.Count(item => Matches(filter, item));
}
