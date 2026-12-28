using System.IO.Hashing;

namespace PhotoChronicles.Core.Hashing;

public enum HashAlgorithmKind
{
    XxHash64,
    XxHash128,
}

/// <summary>
/// Streamingowe liczenie sum kontrolnych plików (XxHash64 / XxHash128).
/// Plik nie jest ładowany do pamięci w całości.
/// </summary>
public static class FileHasher
{
    private const int BufferSize = 1024 * 1024;

    public static async Task<string> HashFileAsync(
        string path,
        HashAlgorithmKind kind = HashAlgorithmKind.XxHash64,
        CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: BufferSize,
            useAsync: true);

        return await HashStreamAsync(stream, kind, cancellationToken);
    }

    public static async Task<string> HashStreamAsync(
        Stream stream,
        HashAlgorithmKind kind = HashAlgorithmKind.XxHash64,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var buffer = new byte[BufferSize];

        return kind switch
        {
            HashAlgorithmKind.XxHash64 => await HashWithAsync(new XxHash64(), stream, buffer, cancellationToken),
            HashAlgorithmKind.XxHash128 => await HashWithAsync(new XxHash128(), stream, buffer, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    private static async Task<string> HashWithAsync(
        NonCryptographicHashAlgorithm algorithm,
        Stream stream,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            algorithm.Append(buffer.AsSpan(0, read));
        }

        return Convert.ToHexStringLower(algorithm.GetCurrentHash());
    }
}
