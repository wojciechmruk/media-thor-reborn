namespace PhotoChronicles.Core.Abstractions;

public interface IPlanner
{
    /// <summary>Recomputes target paths and statuses of scanned files. Nothing changes on disk.</summary>
    /// <param name="targetRoot">Null when no usable target is chosen; existing files are then not checked.</param>
    Task RebuildAsync(string sourceRoot, string? targetRoot, CancellationToken cancellationToken = default);
}
