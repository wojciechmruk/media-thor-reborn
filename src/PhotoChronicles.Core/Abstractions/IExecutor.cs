using PhotoChronicles.Core.Execution;

namespace PhotoChronicles.Core.Abstractions;

public interface IExecutor
{
    /// <summary>
    /// Copies or moves planned files to the target. A problem with one file does not stop the others.
    /// Cancelling keeps the files finished so far.
    /// </summary>
    Task<ExecutionResult> ExecuteAsync(
        string sourceRoot,
        string targetRoot,
        ExecutionMode mode,
        IProgress<ExecutionProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves files back and removes copies made by the session. A copy is removed only when it is unchanged
    /// and its original is in place.
    /// </summary>
    Task<UndoResult> UndoAsync(SessionInfo session, CancellationToken cancellationToken = default);
}
