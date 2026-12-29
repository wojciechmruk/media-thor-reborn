namespace PhotoChronicles.Core.Abstractions;

/// <summary>Disk operations that never overwrite an existing file.</summary>
public interface IFileTransfer
{
    /// <summary>Copies the file and checks that the copy on disk has the expected content.</summary>
    /// <exception cref="IOException">The target exists, or the content differs from the expected one.</exception>
    Task CopyAsync(string from, string to, string expectedSha256, CancellationToken cancellationToken = default);

    /// <exception cref="IOException">The target exists.</exception>
    void Move(string from, string to);
}
