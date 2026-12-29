using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Execution;

public sealed class FileTransfer(IFileHasher hasher) : IFileTransfer
{
    private const int BufferSize = 1024 * 1024;

    public async Task CopyAsync(
        string from, string to, string expectedSha256, CancellationToken cancellationToken = default)
    {
        if (Path.Exists(to))
        {
            throw new IOException($"File already exists: {to}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(to)!);

        // The final name appears only after verification, so an interrupted copy is never mistaken for a photo.
        var temporary = $"{to}.{Guid.NewGuid():N}.tmp";
        try
        {
            await CopyContentAsync(from, temporary, cancellationToken);
            if (await hasher.HashAsync(temporary, cancellationToken) != expectedSha256)
            {
                throw new IOException($"The copy differs from the scanned file, load the folder again: {from}");
            }

            KeepDates(from, temporary);
            File.Move(temporary, to, overwrite: false);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public void Move(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Move(from, to, overwrite: false);
    }

    private static async Task CopyContentAsync(string from, string to, CancellationToken cancellationToken)
    {
        await using var input = new FileStream(
            from, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(
            to, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous);
        await input.CopyToAsync(output, BufferSize, cancellationToken);
        output.Flush(flushToDisk: true);
    }

    private static void KeepDates(string from, string to)
    {
        // Other systems have no way to set the creation date.
        if (OperatingSystem.IsWindows())
        {
            File.SetCreationTimeUtc(to, File.GetCreationTimeUtc(from));
        }

        File.SetLastWriteTimeUtc(to, File.GetLastWriteTimeUtc(from));
    }
}
