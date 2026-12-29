using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;

namespace PhotoChronicles.UI.Sample;

/// <summary>Demo mode never touches the disk.</summary>
public sealed class SampleExecution : IExecutor, IExecutionRepository
{
    public Task<ExecutionResult> ExecuteAsync(
        string sourceRoot, string targetRoot, ExecutionMode mode, IProgress<ExecutionProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new ExecutionResult(0, 0, false, []));

    public Task<UndoResult> UndoAsync(SessionInfo session, CancellationToken cancellationToken = default) =>
        throw NotSupported();

    public Task<SessionInfo?> GetLastSessionAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<SessionInfo?>(null);

    public Task<IReadOnlyList<ExecutionItem>> GetItemsAsync(
        string sourceRoot, CancellationToken cancellationToken = default) => throw NotSupported();

    public Task<long> StartSessionAsync(
        ExecutionMode mode, string sourceRoot, string targetRoot, int totalFiles,
        CancellationToken cancellationToken = default) => throw NotSupported();

    public Task FinishSessionAsync(long sessionId, SessionStatus status, CancellationToken cancellationToken = default) =>
        throw NotSupported();

    public Task<FileAction> BeginActionAsync(
        long sessionId, FileActionKind kind, ExecutionItem item, string to,
        CancellationToken cancellationToken = default) => throw NotSupported();

    public Task CompleteActionAsync(FileAction action, CancellationToken cancellationToken = default) =>
        throw NotSupported();

    public Task FailActionAsync(FileAction action, string error, CancellationToken cancellationToken = default) =>
        throw NotSupported();

    public Task<IReadOnlyList<FileAction>> GetActionsToUndoAsync(
        long sessionId, CancellationToken cancellationToken = default) => throw NotSupported();

    public Task CompleteUndoAsync(FileAction action, CancellationToken cancellationToken = default) =>
        throw NotSupported();

    private static NotSupportedException NotSupported() => new("Not available in demo mode.");
}
