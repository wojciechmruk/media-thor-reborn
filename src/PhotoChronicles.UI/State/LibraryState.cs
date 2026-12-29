using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.UI.State;

/// <summary>Reads the source folder and keeps the plan up to date with the folders and dates chosen by the user.</summary>
public sealed class LibraryState(
    WorkspaceState workspace,
    PlanState plan,
    IFolderScanner scanner,
    IPlanner planner,
    IPlanRepository repository,
    TimeProvider timeProvider) : IDisposable
{
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(100);

    private CancellationTokenSource? _scan;

    public bool IsScanning => _scan is not null;

    public bool CanScan => !IsScanning && workspace.Folder(FolderRole.Source).IsUsable;

    public ScanProgress? Progress { get; private set; }

    /// <summary>Result of the last finished scan; null when it was cancelled or failed.</summary>
    public ScanResult? LastResult { get; private set; }

    /// <summary>Technical message of the last failed scan.</summary>
    public string? Error { get; private set; }

    public event Action? Changed;

    /// <summary>Restores the folders and shows what is already known about them.</summary>
    public async Task LoadAsync()
    {
        await workspace.LoadAsync();
        await RefreshAsync();
    }

    /// <summary>Recomputes the plan. Call after changing a folder.</summary>
    public async Task RefreshAsync()
    {
        var source = workspace.Folder(FolderRole.Source).Path;
        var target = workspace.Folder(FolderRole.Target);
        if (source.Length > 0)
        {
            // Checking the target disk can take a while, so it stays away from the UI thread.
            await Task.Run(() => planner.RebuildAsync(source, target.IsUsable ? target.Path : null));
        }

        await plan.LoadAsync(source);
    }

    public async Task ScanAsync()
    {
        if (!CanScan)
        {
            return;
        }

        var source = workspace.Folder(FolderRole.Source).Path;
        using var cancellation = new CancellationTokenSource();
        _scan = cancellation;
        (Progress, LastResult, Error) = (null, null, null);
        Changed?.Invoke();

        try
        {
            LastResult = await Task.Run(() => scanner.ScanAsync(source, new ThrottledProgress(this), cancellation.Token));
        }
        catch (OperationCanceledException)
        {
            // Files read so far are already saved and are shown below.
        }
        catch (Exception exception)
        {
            Error = exception.Message;
        }

        // Still marked as scanning here, so a second scan cannot start in the middle of planning.
        try
        {
            await RefreshAsync();
        }
        finally
        {
            _scan = null;
            Progress = null;
            Changed?.Invoke();
        }
    }

    public void CancelScan() => _scan?.Cancel();

    public Task SetManualDateAsync(long fileId, DateTime date) =>
        SaveDateAsync(fileId, new DateCandidate(DateSource.Manual, date));

    /// <summary>Returns to the automatically chosen date.</summary>
    public async Task RestoreDateAsync(long fileId)
    {
        var dates = await repository.GetDatesAsync(fileId);
        await SaveDateAsync(fileId, DateSelector.Select(dates, timeProvider.GetLocalNow().DateTime));
    }

    // Closing the window or the tab stops the scan.
    public void Dispose() => _scan?.Cancel();

    private async Task SaveDateAsync(long fileId, DateCandidate? date)
    {
        await repository.SetDateAsync(fileId, date);
        await RefreshAsync();
    }

    /// <summary>Limits screen updates: small files are read much faster than anyone can see.</summary>
    private sealed class ThrottledProgress(LibraryState state) : IProgress<ScanProgress>
    {
        private long _lastReport;

        public void Report(ScanProgress value)
        {
            var isLast = value.ScannedFiles == value.TotalFiles;
            if (!isLast && _lastReport != 0 && state.TimeSince(_lastReport) < ProgressInterval)
            {
                return;
            }

            _lastReport = state.Timestamp();
            state.Progress = value;
            state.Changed?.Invoke();
        }
    }

    private long Timestamp() => timeProvider.GetTimestamp();

    private TimeSpan TimeSince(long timestamp) => timeProvider.GetElapsedTime(timestamp);
}
