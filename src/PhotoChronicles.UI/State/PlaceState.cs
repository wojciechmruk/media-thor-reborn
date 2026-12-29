using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.UI.State;

/// <summary>Names of places from GPS: known ones from the database, new ones from the internet on request.</summary>
public sealed class PlaceState(
    PlanState plan,
    LibraryState library,
    OperationGate gate,
    IPlaceFinder finder,
    IPlaceRepository repository) : IDisposable
{
    private CancellationTokenSource? _running;
    private IReadOnlyList<PlanItem>? _countedItems;
    private PlaceBook _book = new([]);

    public bool IsRunning => _running is not null;

    public bool CanFind => !gate.IsBusy && NewAreaCount > 0;

    /// <summary>Areas to ask the internet about.</summary>
    public int NewAreaCount { get; private set; }

    public PlaceProgress? Progress { get; private set; }

    public string? Error { get; private set; }

    public event Action? Changed;

    public KnownPlace? Find(GeoPoint point) => _book.Find(point);

    /// <summary>Counts new areas again when the plan has changed.</summary>
    public async Task UpdateAsync()
    {
        var items = plan.Items;
        if (ReferenceEquals(items, _countedItems))
        {
            return;
        }

        _countedItems = items;
        var places = await repository.GetAsync();
        _book = new PlaceBook(places);
        NewAreaCount = PlaceBook.FindNewAreas(places, UnnamedPoints(items)).Count;
        Changed?.Invoke();
    }

    public async Task FindAsync()
    {
        if (!CanFind || gate.TryEnter() is not { } pass)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _running = cancellation;
        (Progress, Error) = (null, null);
        Changed?.Invoke();
        try
        {
            var points = UnnamedPoints(plan.Items).ToList();
            await Task.Run(() => finder.FindAsync(points, new Reporter(this), cancellation.Token));
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Places found so far are saved.
        }
        catch (Exception exception)
        {
            Error = exception.Message;
        }

        try
        {
            await library.RefreshAsync();
            await UpdateAsync();
        }
        finally
        {
            _running = null;
            pass.Dispose();
            Changed?.Invoke();
        }
    }

    public void Cancel() => _running?.Cancel();

    /// <summary>Corrects the name for the whole area.</summary>
    public async Task RenameAsync(KnownPlace place, string name)
    {
        await repository.SaveAsync(place with
        {
            Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
            Source = KnownPlace.ManualSource,
        });
        await library.RefreshAsync();
        await UpdateAsync();
    }

    public void Dispose() => _running?.Cancel();

    // Files that already have a name do not need the internet, so their positions stay on this computer.
    private static IEnumerable<GeoPoint> UnnamedPoints(IEnumerable<PlanItem> items) =>
        items
            .Where(item => item is { EventName.Length: 0, Date: not null } && item.Status != PlanStatus.Duplicate)
            .Select(item => item.Location)
            .OfType<GeoPoint>();

    private sealed class Reporter(PlaceState state) : IProgress<PlaceProgress>
    {
        public void Report(PlaceProgress value)
        {
            state.Progress = value;
            state.Changed?.Invoke();
        }
    }
}
