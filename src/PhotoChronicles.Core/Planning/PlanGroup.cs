using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Planning;

/// <summary>Files taken on one day; Day is null for files without a date.</summary>
public sealed record PlanGroup(DateOnly? Day, IReadOnlyList<PlanItem> Items)
{
    public int IncludedCount => Items.Count(item => item.IncludedInPlan);

    public bool IsIncluded => IncludedCount == Items.Count;

    public long SizeBytes => Items.Sum(item => item.SizeBytes);

    /// <summary>Different names of events and places of that day, in the order of files.</summary>
    public IReadOnlyList<string> Names =>
        Items.Select(item => item.EventName).Where(name => name.Length > 0).Distinct().ToList();

    /// <summary>Oldest day first, files without a date last. The order of files inside a day does not change.</summary>
    public static IReadOnlyList<PlanGroup> ByDay(IEnumerable<PlanItem> items) =>
        items
            .GroupBy(item => item.Date is { } date ? DateOnly.FromDateTime(date.DateTime) : (DateOnly?)null)
            .OrderBy(group => group.Key ?? DateOnly.MaxValue)
            .Select(group => new PlanGroup(group.Key, group.ToList()))
            .ToList();
}
