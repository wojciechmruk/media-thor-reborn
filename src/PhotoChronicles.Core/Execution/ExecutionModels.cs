using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Execution;

public enum ExecutionMode
{
    /// <summary>Originals stay where they are.</summary>
    Copy,

    /// <summary>Files go to the target and duplicates to the duplicates folder. No additional space is needed on one disk.</summary>
    Move,
}

public enum SessionStatus
{
    Running,
    Completed,
    Cancelled,
    Failed,
    Undone,
    PartiallyUndone,
}

public enum FileActionKind
{
    Copy,
    Move,

    /// <summary>A duplicate moved to the duplicates folder.</summary>
    SetAside,
}

/// <summary>A planned file. TargetPath is relative and null for duplicates.</summary>
public sealed record ExecutionItem(
    long Id,
    string Path,
    string Sha256,
    long SizeBytes,
    long LastWriteUtcTicks,
    string? TargetPath,
    PlanStatus Status,
    bool IsIncluded,
    long? CompanionOfId);

/// <summary>One entry of the action log: a file copied or moved from From to To.</summary>
public sealed record FileAction(long Id, long FileId, FileActionKind Kind, string From, string To, string Sha256);

public sealed record SessionInfo(
    long Id,
    ExecutionMode Mode,
    SessionStatus Status,
    DateTime StartedAtUtc,
    string SourceRoot,
    string TargetRoot,
    int SortedFiles)
{
    public bool CanUndo => Status is not SessionStatus.Undone;
}

public sealed record ExecutionProgress(int TotalFiles, int DoneFiles, long TotalBytes, long DoneBytes);

public sealed record FileFailure(string Path, string Error);

public sealed record ExecutionResult(
    int SortedFiles,
    int SetAsideFiles,
    bool IsCancelled,
    IReadOnlyList<FileFailure> Failures);

/// <summary>RestoredFiles were moved back; RemovedCopies had their originals in place.</summary>
public sealed record UndoResult(int RestoredFiles, int RemovedCopies, IReadOnlyList<FileFailure> Failures);
