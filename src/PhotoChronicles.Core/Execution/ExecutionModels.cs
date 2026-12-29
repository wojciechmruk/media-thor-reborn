using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Execution;

public enum ExecutionMode
{
    /// <summary>Originals stay where they are.</summary>
    Copy,

    /// <summary>After a verified copy the original is moved to the originals folder. Nothing is ever deleted.</summary>
    SetAside,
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
    SetAside,
}

/// <summary>A planned file. TargetPath is relative and null for duplicates.</summary>
public sealed record ExecutionItem(
    long Id,
    string Path,
    string Sha256,
    long SizeBytes,
    string? TargetPath,
    PlanStatus Status,
    bool IsIncluded,
    long? CompanionOfId);

/// <summary>One entry of the action log: a file created at To from the content at From.</summary>
public sealed record FileAction(long Id, long FileId, FileActionKind Kind, string From, string To, string Sha256);

public sealed record SessionInfo(
    long Id,
    ExecutionMode Mode,
    SessionStatus Status,
    DateTime StartedAtUtc,
    string TargetRoot,
    int CopiedFiles)
{
    public bool CanUndo => Status is not SessionStatus.Undone;
}

public sealed record ExecutionProgress(int TotalFiles, int DoneFiles, long TotalBytes, long DoneBytes);

public sealed record FileFailure(string Path, string Error);

public sealed record ExecutionResult(
    int CopiedFiles,
    int SetAsideFiles,
    bool IsCancelled,
    IReadOnlyList<FileFailure> Failures);

public sealed record UndoResult(int RestoredFiles, int RemovedCopies, IReadOnlyList<FileFailure> Failures);
