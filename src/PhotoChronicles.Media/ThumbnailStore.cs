using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Thumbnails;

namespace PhotoChronicles.Media;

/// <summary>Keeps thumbnails as "ab/abcd….jpg" files in their own folder, named after the content hash.</summary>
public sealed partial class ThumbnailStore(string folder, IEnumerable<IThumbnailGenerator> generators) : IThumbnailStore
{
    private const int Size = 320;
    private const int MaxParallel = 3;

    private readonly Dictionary<MediaKind, IThumbnailGenerator> _generators =
        generators.ToDictionary(generator => generator.Kind);

    // Files without a thumbnail are remembered until restart, so scrolling does not retry them endlessly.
    private readonly ConcurrentDictionary<string, bool> _failed = new();
    private readonly SemaphoreSlim _slots = new(MaxParallel);

    public string Folder => folder;

    public bool SupportsVideo => _generators.TryGetValue(MediaKind.Video, out var generator) && generator.IsAvailable;

    public async Task<byte[]?> GetAsync(ThumbnailRequest request, CancellationToken cancellationToken = default)
    {
        if (!HashPattern().IsMatch(request.Hash) || _failed.ContainsKey(request.Hash))
        {
            return null;
        }

        var path = Path.Combine(folder, request.Hash[..2], request.Hash + ".jpg");
        if (await TryReadAsync(path, cancellationToken) is { } existing)
        {
            return existing;
        }

        await _slots.WaitAsync(cancellationToken);
        try
        {
            // A duplicate of this file may have been handled while waiting.
            return await TryReadAsync(path, cancellationToken) ?? await CreateAsync(request, path, cancellationToken);
        }
        finally
        {
            _slots.Release();
        }
    }

    public Task<int> ClearAsync(CancellationToken cancellationToken = default) => Task.Run(
        () =>
        {
            _failed.Clear();
            if (!Directory.Exists(folder))
            {
                return 0;
            }

            // Only own files are removed, in case the folder is shared with something else.
            var count = 0;
            foreach (var path in Directory.EnumerateFiles(folder, "*.jpg", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (HashPattern().IsMatch(Path.GetFileNameWithoutExtension(path)))
                {
                    File.Delete(path);
                    count++;
                }
            }

            return count;
        },
        cancellationToken);

    private async Task<byte[]?> CreateAsync(ThumbnailRequest request, string path, CancellationToken cancellationToken)
    {
        // Written under another name first, so an interrupted run never leaves half of a picture.
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (await _generators[request.Kind].TryCreateAsync(request.Path, temporary, Size, cancellationToken))
            {
                File.Move(temporary, path, overwrite: true);
                return await TryReadAsync(path, cancellationToken);
            }

            _failed[request.Hash] = true;
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Disconnected drive or full disk: no picture now, but worth trying again later.
            return null;
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static async Task<byte[]?> TryReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return await File.ReadAllBytesAsync(path, cancellationToken);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex HashPattern();
}
