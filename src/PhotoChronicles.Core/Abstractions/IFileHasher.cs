namespace PhotoChronicles.Core.Abstractions;

public interface IFileHasher
{
    /// <summary>Returns the SHA-256 of the file content as 64 lowercase hex characters.</summary>
    /// <exception cref="IOException">The file cannot be read or changed while being read.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
    Task<string> HashAsync(string path, CancellationToken cancellationToken = default);
}
