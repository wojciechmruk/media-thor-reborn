using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.State;

/// <summary>Stan widoku Dry-Run: pliki, aktywny filtr i zaznaczony plik.</summary>
public sealed class PlanState
{
    private IReadOnlyList<PlanItem> _items = [];

    public IReadOnlyList<PlanItem> Items => _items;

    public PlanFilter Filter { get; private set; } = PlanFilter.All;

    public long? SelectedId { get; private set; }

    public bool IsLoaded { get; private set; }

    public IReadOnlyList<PlanItem> Visible => PlanFilterRules.Apply(Filter, _items);

    public PlanItem? Selected => _items.FirstOrDefault(item => item.Id == SelectedId);

    public int DuplicateCount => PlanFilterRules.Count(PlanFilter.Duplicates, _items);

    public int WarningCount =>
        PlanFilterRules.Count(PlanFilter.MultipleLocationsInDay, _items)
        + PlanFilterRules.Count(PlanFilter.MissingDate, _items);

    public event Action? Changed;

    public async Task LoadAsync(IPlanRepository repository, CancellationToken cancellationToken = default)
    {
        if (IsLoaded)
        {
            return;
        }

        _items = await repository.GetPlanAsync(cancellationToken);
        IsLoaded = true;
        Changed?.Invoke();
    }

    public void SetFilter(PlanFilter filter) => Update(() => Filter = filter);

    public void Select(long? id) => Update(() => SelectedId = id);

    public void SetIncluded(long id, bool included) => Update(() =>
        _items = _items
            .Select(item => item.Id == id ? item with { IncludedInPlan = included } : item)
            .ToList());

    private void Update(Action change)
    {
        change();
        Changed?.Invoke();
    }
}
