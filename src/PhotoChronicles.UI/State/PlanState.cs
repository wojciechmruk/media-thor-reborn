using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.State;

/// <summary>State of the file list: files, active filter, search text, grouping and selected file.</summary>
public sealed class PlanState(IPlanRepository repository)
{
    private IReadOnlyList<PlanItem> _items = [];
    private IReadOnlyList<PlanItem> _visible = [];
    private readonly HashSet<DateOnly?> _collapsedDays = [];

    public IReadOnlyList<PlanItem> Items => _items;

    public IReadOnlyList<PlanItem> Visible => _visible;

    /// <summary>Visible files, with headings of days when they are grouped.</summary>
    public IReadOnlyList<PlanRow> Rows { get; private set; } = [];

    public bool IsVisibleIncluded => _visible.Count > 0 && _visible.All(item => item.IncludedInPlan);

    public bool IsGrouped { get; private set; }

    public PlanFilter Filter { get; private set; } = PlanFilter.All;

    public string Search { get; private set; } = string.Empty;

    public long? SelectedId { get; private set; }

    public PlanItem? Selected => _items.FirstOrDefault(item => item.Id == SelectedId);

    public int DuplicateCount => PlanFilterRules.Count(PlanFilter.Duplicates, _items);

    public int WarningCount =>
        PlanFilterRules.Count(PlanFilter.MultipleLocationsInDay, _items)
        + PlanFilterRules.Count(PlanFilter.MissingDate, _items);

    public event Action? Changed;

    /// <summary>Shows files of the source folder; an empty path clears the list.</summary>
    public async Task LoadAsync(string sourceRoot, CancellationToken cancellationToken = default)
    {
        var items = sourceRoot.Length == 0 ? [] : await repository.GetPlanAsync(sourceRoot, cancellationToken);
        Update(() => _items = items);
    }

    public void SetFilter(PlanFilter filter) => Update(() => Filter = filter);

    public void SetSearch(string? text) => Update(() => Search = text?.Trim() ?? string.Empty);

    public void Select(long? id) => Update(() => SelectedId = id);

    public void SetGrouped(bool isGrouped) => Update(() => IsGrouped = isGrouped);

    /// <summary>Hides or shows files of the day under its heading.</summary>
    public void ToggleGroup(DateOnly? day) => Update(() =>
    {
        if (!_collapsedDays.Remove(day))
        {
            _collapsedDays.Add(day);
        }
    });

    public async Task SetIncludedAsync(IEnumerable<PlanItem> items, bool included)
    {
        var ids = items.Select(item => item.Id).ToHashSet();
        await repository.SetIncludedAsync(ids, included);
        Update(() => _items = _items
            .Select(item => ids.Contains(item.Id) ? item with { IncludedInPlan = included } : item)
            .ToList());
    }

    private void Update(Action change)
    {
        change();
        _visible = PlanFilterRules.Apply(Filter, _items)
            .Where(item => item.FileName.Contains(Search, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        Rows = CreateRows().ToList();
        Changed?.Invoke();
    }

    private IEnumerable<PlanRow> CreateRows()
    {
        if (!IsGrouped)
        {
            return _visible.Select(item => new PlanRow.File(item));
        }

        return PlanGroup.ByDay(_visible).SelectMany(group =>
        {
            var isExpanded = !_collapsedDays.Contains(group.Day);
            return isExpanded
                ? group.Items.Select(PlanRow (item) => new PlanRow.File(item)).Prepend(new PlanRow.Heading(group, isExpanded))
                : [new PlanRow.Heading(group, isExpanded)];
        });
    }
}
