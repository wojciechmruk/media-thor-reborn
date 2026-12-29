using System.Security.Cryptography;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Hashing;

/// <summary>Streams the file through SHA-256, so its size does not affect memory use.</summary>
public sealed class Sha256FileHasher : IFileHasher
{
    private const int BufferSize = 1024 * 1024;

    public async Task<string> HashAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

        var before = Snapshot(stream);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        if (Snapshot(stream) != before)
        {
            throw new IOException($"File changed while it was being read: {path}");
        }

        return Convert.ToHexStringLower(hash);
    }

    private static (long Length, DateTime LastWrite) Snapshot(FileStream stream) =>
        (stream.Length, File.GetLastWriteTimeUtc(stream.SafeFileHandle));
}
