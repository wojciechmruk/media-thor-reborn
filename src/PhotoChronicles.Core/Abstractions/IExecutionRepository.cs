using PhotoChronicles.Core.Execution;

namespace PhotoChronicles.Core.Abstractions;

/// <summary>Action log. An action is written before the disk is touched, so a crash leaves a trace to undo.</summary>
public interface IExecutionRepository
{
    Task<IReadOnlyList<ExecutionItem>> GetItemsAsync(string sourceRoot, CancellationToken cancellationToken = default);

    Task<long> StartSessionAsync(
        ExecutionMode mode, string sourceRoot, string targetRoot, int totalFiles, CancellationToken cancellationToken = default);

    Task FinishSessionAsync(long sessionId, SessionStatus status, CancellationToken cancellationToken = default);

    Task<SessionInfo?> GetLastSessionAsync(CancellationToken cancellationToken = default);

    Task<FileAction> BeginActionAsync(
        long sessionId, FileActionKind kind, ExecutionItem item, string to, CancellationToken cancellationToken = default);

    /// <summary>Closes the action and updates known files: a copy is added, a file put aside gets its new path.</summary>
    Task CompleteActionAsync(FileAction action, CancellationToken cancellationToken = default);

    Task FailActionAsync(FileAction action, string error, CancellationToken cancellationToken = default);

    /// <summary>Returns finished and interrupted actions, newest first.</summary>
    Task<IReadOnlyList<FileAction>> GetActionsToUndoAsync(long sessionId, CancellationToken cancellationToken = default);

    Task CompleteUndoAsync(FileAction action, CancellationToken cancellationToken = default);
}
