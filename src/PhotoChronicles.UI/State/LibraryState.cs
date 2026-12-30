using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.UI.State;

/// <summary>Reads the source folder and keeps the plan up to date with the folders and dates chosen by the user.</summary>
public sealed class LibraryState(
    WorkspaceState workspace,
    PlanState plan,
    OperationGate gate,
    IFolderScanner scanner,
    IPlanner planner,
    IPlanRepository repository,
    IFolderNameRepository folderNames,
    TimeProvider timeProvider) : IDisposable
{
    private CancellationTokenSource? _scan;

    public bool IsScanning => _scan is not null;

    public bool CanScan => !gate.IsBusy && workspace.Folder(FolderRole.Source).IsUsable;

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
        var source = workspace.SourcePath;
        var target = workspace.IsReady ? workspace.TargetPath : null;
        if (source.Length > 0)
        {
            // Checking the target disk can take a while, so it stays away from the UI thread.
            await Task.Run(() => planner.RebuildAsync(source, target));
        }

        await plan.LoadAsync(source);
    }

    public async Task ScanAsync()
    {
        if (!CanScan || gate.TryEnter() is not { } pass)
        {
            return;
        }

        var source = workspace.SourcePath;
        using var cancellation = new CancellationTokenSource();
        _scan = cancellation;
        (Progress, LastResult, Error) = (null, null, null);
        Changed?.Invoke();

        try
        {
            LastResult = await Task.Run(() => scanner.ScanAsync(source, CreateProgress(), cancellation.Token));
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
            pass.Dispose();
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

    /// <summary>Keeps this file among identical ones.</summary>
    public async Task KeepCopyAsync(long fileId)
    {
        await repository.SetPreferredAsync(fileId);
        await RefreshAsync();
    }

    /// <summary>Names all files of a source folder. Null returns to the automatic name.</summary>
    public async Task SetFolderNameAsync(string folder, string? name)
    {
        await folderNames.SetAsync(folder, name);
        await RefreshAsync();
    }

    /// <summary>Moves the folder whole to the target, or sorts its files again.</summary>
    public async Task SetFolderKeptAsync(string folder, bool isKept)
    {
        await folderNames.SetKeptAsync(folder, isKept);
        await RefreshAsync();
    }

    // Closing the window or the tab stops the scan.
    public void Dispose() => _scan?.Cancel();

    private ThrottledProgress<ScanProgress> CreateProgress() => new(
        timeProvider,
        progress => progress.ScannedFiles == progress.TotalFiles,
        progress =>
        {
            Progress = progress;
            Changed?.Invoke();
        });

    private async Task SaveDateAsync(long fileId, DateCandidate? date)
    {
        await repository.SetDateAsync(fileId, date);
        await RefreshAsync();
    }
}
