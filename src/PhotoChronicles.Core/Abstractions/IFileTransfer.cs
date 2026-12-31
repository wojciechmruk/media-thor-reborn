namespace PhotoChronicles.Core.Abstractions;

/// <summary>Disk operations that never overwrite an existing file.</summary>
public interface IFileTransfer
{
    /// <summary>Copies the file and checks that the copy on disk has the expected content.</summary>
    /// <exception cref="IOException">The target exists, or the content differs from the expected one.</exception>
    Task CopyAsync(string from, string to, string expectedSha256, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the file. On one disk this is an instant rename that needs no space. Between disks the file is copied,
    /// checked and only then removed from the old place.
    /// </summary>
    /// <exception cref="IOException">The target exists, or the copy on the other disk differs.</exception>
    Task MoveAsync(string from, string to, CancellationToken cancellationToken = default);
}
