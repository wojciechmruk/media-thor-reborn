using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.State;

/// <param name="Files">Photos and videos to copy.</param>
/// <param name="Duplicates">Identical files that will not be copied.</param>
public sealed record ExecutionSummary(int Files, long Bytes, int Duplicates);

/// <summary>Carries out the plan and undoes the last session.</summary>
public sealed class ExecutionState(
    WorkspaceState workspace,
    PlanState plan,
    LibraryState library,
    OperationGate gate,
    IExecutor executor,
    IExecutionRepository log,
    TimeProvider timeProvider) : IDisposable
{
    private CancellationTokenSource? _running;

    public bool IsRunning => _running is not null;

    public bool CanExecute => !gate.IsBusy && workspace.IsReady && Summary is not { Files: 0, Duplicates: 0 };

    public bool CanUndo => !gate.IsBusy && LastSession is { CanUndo: true };

    public ExecutionSummary Summary
    {
        get
        {
            var included = plan.Items.Where(item => item.IncludedInPlan).ToLookup(item => item.Status == PlanStatus.Duplicate);
            return new ExecutionSummary(
                included[false].Count(), included[false].Sum(item => item.SizeBytes), included[true].Count());
        }
    }

    public ExecutionProgress? Progress { get; private set; }

    public ExecutionResult? LastResult { get; private set; }

    public UndoResult? LastUndo { get; private set; }

    public SessionInfo? LastSession { get; private set; }

    public string? Error { get; private set; }

    public event Action? Changed;

    public async Task LoadAsync()
    {
        LastSession = await log.GetLastSessionAsync();
        Changed?.Invoke();
    }

    public Task ExecuteAsync() => CanExecute
        ? RunAsync(async token => LastResult = await executor.ExecuteAsync(
            workspace.SourcePath, workspace.TargetPath, workspace.Mode, CreateProgress(), token))
        : Task.CompletedTask;

    public Task UndoAsync() => CanUndo && LastSession is { } session
        ? RunAsync(async token => LastUndo = await executor.UndoAsync(session, token))
        : Task.CompletedTask;

    public void Cancel() => _running?.Cancel();

    // Closing the window or the tab stops after the current file.
    public void Dispose() => _running?.Cancel();

    private async Task RunAsync(Func<CancellationToken, Task> operation)
    {
        using var pass = gate.TryEnter();
        if (pass is null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _running = cancellation;
        (Progress, LastResult, LastUndo, Error) = (null, null, null, null);
        Changed?.Invoke();

        try
        {
            await Task.Run(() => operation(cancellation.Token));
        }
        catch (OperationCanceledException)
        {
            // What was done so far is in the log and can still be undone.
        }
        catch (Exception exception)
        {
            Error = exception.Message;
        }

        try
        {
            await library.RefreshAsync();
            LastSession = await log.GetLastSessionAsync();
        }
        finally
        {
            _running = null;
            pass.Dispose();
            Changed?.Invoke();
        }
    }

    private ThrottledProgress<ExecutionProgress> CreateProgress() => new(
        timeProvider,
        progress => progress.DoneFiles == progress.TotalFiles,
        progress =>
        {
            Progress = progress;
            Changed?.Invoke();
        });
}
