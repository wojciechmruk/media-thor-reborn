using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.State;

/// <summary>Dry-Run view state: files, active filter, search text and selected file.</summary>
public sealed class PlanState(IPlanRepository repository)
{
    private IReadOnlyList<PlanItem> _items = [];
    private IReadOnlyList<PlanItem> _visible = [];

    public IReadOnlyList<PlanItem> Items => _items;

    public IReadOnlyList<PlanItem> Visible => _visible;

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

    public async Task SetIncludedAsync(long id, bool included)
    {
        await repository.SetIncludedAsync(id, included);
        Update(() => _items = _items
            .Select(item => item.Id == id ? item with { IncludedInPlan = included } : item)
            .ToList());
    }

    private void Update(Action change)
    {
        change();
        _visible = PlanFilterRules.Apply(Filter, _items)
            .Where(item => item.FileName.Contains(Search, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        Changed?.Invoke();
    }
}
