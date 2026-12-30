using System.Diagnostics;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Scanning;

/// <summary>
/// Scans a folder into the database. Only new or changed files are hashed and have their metadata read. Files are read one by one,
/// because parallel reads slow down hard drives and network shares.
/// </summary>
public sealed class FolderScanner(
    IFileDiscovery discovery,
    IFileHasher hasher,
    IMetadataReader metadataReader,
    IScanRepository repository) : IFolderScanner
{
    /// <summary>Raise when metadata reading improves, so that known files are read again.</summary>
    public const int MetadataVersion = 2;

    private const int BatchSize = 200;
    private static readonly TimeSpan BatchInterval = TimeSpan.FromSeconds(5);

    public async Task<ScanResult> ScanAsync(
        string root,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        root = PathRules.Normalize(root);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException($"Folder does not exist: {root}");
        }

        var scanId = await repository.StartAsync(root, cancellationToken);
        try
        {
            return await RunAsync(scanId, root, progress, cancellationToken);
        }
        catch (Exception exception)
        {
            var status = exception is OperationCanceledException ? ScanStatus.Cancelled : ScanStatus.Failed;
            await repository.AbortAsync(scanId, status, CancellationToken.None);
            throw;
        }
    }

    private async Task<ScanResult> RunAsync(
        long scanId,
        string root,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var found = discovery.Discover(root, cancellationToken);
        var known = await repository.GetKnownFilesAsync(root, cancellationToken);
        var knownByPath = IndexByPath(known);

        var total = found.Files.Count + found.UnreadableFiles.Count;
        var errors = found.UnreadableFiles.Count;
        var scanned = errors;
        var hashed = 0;
        var unchanged = 0;
        var batch = new List<ScannedFile>();
        var sinceSave = Stopwatch.StartNew();

        try
        {
            foreach (var file in found.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var previous = knownByPath.GetValueOrDefault(file.Path);
                var isUnchanged = IsUnchanged(file, previous);
                var result = await ReadAsync(file, previous, isUnchanged, cancellationToken);

                batch.Add(result);
                scanned++;
                hashed += !isUnchanged && result.Error is null ? 1 : 0;
                unchanged += isUnchanged && result.Error is null ? 1 : 0;
                errors += result.Error is null ? 0 : 1;
                progress?.Report(Progress());

                if (batch.Count >= BatchSize || sinceSave.Elapsed >= BatchInterval)
                {
                    await SaveBatchAsync(cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Hashing large videos is expensive, so keep what is already done.
            await SaveBatchAsync(CancellationToken.None);
            throw;
        }

        await SaveBatchAsync(cancellationToken);

        var missing = FindMissing(known, found);
        await repository.CompleteAsync(scanId, missing, CompanionMatcher.Match(found.Files), cancellationToken);

        return new ScanResult(
            scanId, total, hashed, unchanged, errors, missing.Count, found.UnreadableDirectories);

        ScanProgress Progress() => new(total, scanned, errors);

        async Task SaveBatchAsync(CancellationToken token)
        {
            await repository.SaveAsync(scanId, batch, Progress(), token);
            batch.Clear();
            sinceSave.Restart();
        }
    }

    private async Task<ScannedFile> ReadAsync(
        DiscoveredFile file,
        KnownFile? previous,
        bool isUnchanged,
        CancellationToken cancellationToken)
    {
        try
        {
            var sha256 = isUnchanged ? previous!.Sha256 : await hasher.HashAsync(file.Path, cancellationToken);
            var needsMetadata = file.Kind != ScannedFileKind.Companion
                && !(isUnchanged && previous!.MetadataVersion == MetadataVersion);
            return new ScannedFile(
                previous?.Id, file, sha256, null, needsMetadata ? metadataReader.Read(file) : null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ScannedFile(previous?.Id, file, null, exception.Message);
        }
    }

    private static bool IsUnchanged(DiscoveredFile file, KnownFile? previous) =>
        previous?.Sha256 is not null
        && previous.SizeBytes == file.SizeBytes
        && previous.LastWriteUtcTicks == file.LastWriteUtcTicks;

    // A path can have several rows from the past; the present one wins, then the newest.
    private static Dictionary<string, KnownFile> IndexByPath(IEnumerable<KnownFile> known) =>
        known
            .GroupBy(file => file.Path, PathRules.Comparer)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(file => file.IsPresent).ThenByDescending(file => file.Id).First(),
                PathRules.Comparer);

    private static IReadOnlyList<long> FindMissing(IEnumerable<KnownFile> known, DiscoveryResult found)
    {
        // An unmounted drive looks like an empty folder; that must not mark the whole archive as missing.
        if (found.Files.Count == 0)
        {
            return [];
        }

        var seen = found.Files.Select(file => file.Path).Concat(found.UnreadableFiles).ToHashSet(PathRules.Comparer);

        return known
            .Where(file => file.IsPresent && !seen.Contains(file.Path))
            .Where(file => !found.UnreadableDirectories.Any(directory => PathRules.IsUnder(file.Path, directory)))
            .Select(file => file.Id)
            .ToList();
    }
}
