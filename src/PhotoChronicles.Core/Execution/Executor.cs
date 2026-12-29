using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Execution;

public sealed class Executor(
    IExecutionRepository log,
    IPlanRepository plan,
    IFileTransfer transfer,
    IFileHasher hasher) : IExecutor
{
    public async Task<ExecutionResult> ExecuteAsync(
        string sourceRoot,
        string targetRoot,
        ExecutionMode mode,
        IProgress<ExecutionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var items = await log.GetItemsAsync(sourceRoot, cancellationToken);
        var archived = await plan.GetArchivedHashesAsync(targetRoot, cancellationToken);
        var groups = GroupWithCompanions(items);
        var total = groups.Where(group => group.Owner.TargetPath is not null).Sum(group => group.Files.Count);

        var sessionId = await log.StartSessionAsync(mode, sourceRoot, targetRoot, total, cancellationToken);
        var run = new Run(log, transfer, sessionId, sourceRoot, targetRoot, mode, progress, groups, archived);
        try
        {
            var result = await run.ExecuteAsync(cancellationToken);
            await log.FinishSessionAsync(
                sessionId, result.IsCancelled ? SessionStatus.Cancelled : SessionStatus.Completed, CancellationToken.None);
            return result;
        }
        catch
        {
            await log.FinishSessionAsync(sessionId, SessionStatus.Failed, CancellationToken.None);
            throw;
        }
    }

    public async Task<UndoResult> UndoAsync(SessionInfo session, CancellationToken cancellationToken = default)
    {
        var failures = new List<FileFailure>();
        var restored = 0;
        var removed = 0;

        foreach (var action in await log.GetActionsToUndoAsync(session.Id, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (action.Kind == FileActionKind.SetAside)
                {
                    restored += Restore(action) ? 1 : 0;
                }
                else
                {
                    removed += await RemoveCopyAsync(action, session.TargetRoot, cancellationToken) ? 1 : 0;
                }

                await log.CompleteUndoAsync(action, cancellationToken);
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                failures.Add(new FileFailure(action.To, exception.Message));
            }
        }

        await log.FinishSessionAsync(
            session.Id, failures.Count == 0 ? SessionStatus.Undone : SessionStatus.PartiallyUndone, cancellationToken);
        return new UndoResult(restored, removed, failures);
    }

    // Returns false when an interrupted action never reached the disk.
    private bool Restore(FileAction action)
    {
        if (!File.Exists(action.To) && File.Exists(action.From))
        {
            return false;
        }

        transfer.Move(action.To, action.From);
        return true;
    }

    private async Task<bool> RemoveCopyAsync(FileAction action, string targetRoot, CancellationToken cancellationToken)
    {
        if (!File.Exists(action.To))
        {
            return false;
        }

        // The copy may be the only one left, or may have been edited since. Both must survive.
        if (!File.Exists(action.From))
        {
            throw new IOException($"The original is missing, so the copy is kept: {action.From}");
        }

        if (await hasher.HashAsync(action.To, cancellationToken) != action.Sha256
            || await hasher.HashAsync(action.From, cancellationToken) != action.Sha256)
        {
            throw new IOException($"The file was changed after copying, so it is kept: {action.To}");
        }

        File.Delete(action.To);
        RemoveEmptyFolders(Path.GetDirectoryName(action.To), targetRoot);
        return true;
    }

    private static void RemoveEmptyFolders(string? folder, string targetRoot)
    {
        while (folder is not null
            && PathRules.IsUnder(folder, targetRoot)
            && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
            folder = Path.GetDirectoryName(folder);
        }
    }

    private static IReadOnlyList<FileGroup> GroupWithCompanions(IReadOnlyList<ExecutionItem> items)
    {
        var ids = items.Select(item => item.Id).ToHashSet();
        var companions = items.Where(IsAttached).ToLookup(item => item.CompanionOfId!.Value);
        return items
            .Where(item => !IsAttached(item) && item.IsIncluded)
            .Select(owner => new FileGroup(owner, [owner, .. companions[owner.Id]]))
            .ToList();

        bool IsAttached(ExecutionItem item) => item.CompanionOfId is { } owner && ids.Contains(owner);
    }

    private static bool IsFileProblem(Exception exception) => exception is IOException or UnauthorizedAccessException;

    /// <summary>A photo or video together with its companions; they are handled as one.</summary>
    private sealed record FileGroup(ExecutionItem Owner, IReadOnlyList<ExecutionItem> Files);

    /// <summary>State of a single execution.</summary>
    private sealed class Run(
        IExecutionRepository log,
        IFileTransfer transfer,
        long sessionId,
        string sourceRoot,
        string targetRoot,
        ExecutionMode mode,
        IProgress<ExecutionProgress>? progress,
        IReadOnlyList<FileGroup> groups,
        IReadOnlySet<string> archived)
    {
        private readonly HashSet<string> _safe = [.. archived];
        private readonly List<FileFailure> _failures = [];
        private int _done;
        private long _doneBytes;
        private int _copied;
        private int _setAside;

        public async Task<ExecutionResult> ExecuteAsync(CancellationToken cancellationToken)
        {
            var planned = groups.Where(group => group.Owner.TargetPath is not null).ToList();
            var files = planned.Sum(group => group.Files.Count);
            var bytes = planned.Sum(group => group.Files.Sum(file => file.SizeBytes));
            var isCancelled = false;

            try
            {
                foreach (var group in planned)
                {
                    if (await CopyGroupAsync(group, cancellationToken))
                    {
                        _safe.Add(group.Owner.Sha256);
                        await SetAsideAsync(group);
                    }

                    _done += group.Files.Count;
                    _doneBytes += group.Files.Sum(file => file.SizeBytes);
                    progress?.Report(new ExecutionProgress(files, _done, bytes, _doneBytes));
                }

                // Duplicates come last: they may be put aside only when their content is safe in the target.
                foreach (var group in groups.Where(group =>
                    group.Owner.Status == PlanStatus.Duplicate && _safe.Contains(group.Owner.Sha256)))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await SetAsideAsync(group);
                }
            }
            catch (OperationCanceledException)
            {
                isCancelled = true;
            }

            return new ExecutionResult(_copied, _setAside, isCancelled, _failures);
        }

        private async Task<bool> CopyGroupAsync(FileGroup group, CancellationToken cancellationToken)
        {
            var isComplete = true;
            foreach (var file in group.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var target = Path.Combine([targetRoot, .. file.TargetPath!.Split('/')]);
                var isCopied = await RunActionAsync(
                    FileActionKind.Copy, file, target,
                    () => transfer.CopyAsync(file.Path, target, file.Sha256, cancellationToken));
                _copied += isCopied ? 1 : 0;
                isComplete &= isCopied;
            }

            return isComplete;
        }

        // Not cancellable: a rename is instant, and stopping halfway would split a video from its companions.
        private async Task SetAsideAsync(FileGroup group)
        {
            if (mode != ExecutionMode.SetAside)
            {
                return;
            }

            foreach (var file in group.Files)
            {
                var target = FindFreePath(Path.Combine(
                    WorkFolders.Originals(sourceRoot), Path.GetRelativePath(sourceRoot, file.Path)));
                _setAside += await RunActionAsync(FileActionKind.SetAside, file, target, () =>
                {
                    transfer.Move(file.Path, target);
                    return Task.CompletedTask;
                }) ? 1 : 0;
            }
        }

        private async Task<bool> RunActionAsync(FileActionKind kind, ExecutionItem file, string to, Func<Task> work)
        {
            var action = await log.BeginActionAsync(sessionId, kind, file, to, CancellationToken.None);
            try
            {
                await work();
            }
            catch (Exception exception) when (IsFileProblem(exception) || exception is OperationCanceledException)
            {
                await log.FailActionAsync(action, exception.Message, CancellationToken.None);
                if (exception is OperationCanceledException)
                {
                    throw;
                }

                _failures.Add(new FileFailure(file.Path, exception.Message));
                return false;
            }

            await log.CompleteActionAsync(action, CancellationToken.None);
            return true;
        }

        private static string FindFreePath(string path)
        {
            var candidate = path;
            for (var number = 2; Path.Exists(candidate); number++)
            {
                candidate = Path.Combine(
                    Path.GetDirectoryName(path)!,
                    $"{Path.GetFileNameWithoutExtension(path)}_{number}{Path.GetExtension(path)}");
            }

            return candidate;
        }
    }
}
