using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Abstractions;

public interface IScanRepository
{
    /// <summary>Records a new running scan and returns its id.</summary>
    Task<long> StartAsync(string root, CancellationToken cancellationToken = default);

    /// <summary>Returns present and missing files located under the root.</summary>
    Task<IReadOnlyList<KnownFile>> GetKnownFilesAsync(string root, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a batch atomically. When the content hash of a known file changes, everything derived
    /// from the old content (dates, GPS, device, plan) is cleared. A date set by the user is never replaced.
    /// </summary>
    Task SaveAsync(
        long scanId,
        IReadOnlyCollection<ScannedFile> files,
        ScanProgress progress,
        CancellationToken cancellationToken = default);

    /// <summary>Links companions to videos, marks missing files and completes the scan, all atomically.</summary>
    Task CompleteAsync(
        long scanId,
        IReadOnlyCollection<long> missingFileIds,
        IReadOnlyDictionary<string, string?> videoByCompanion,
        CancellationToken cancellationToken = default);

    /// <summary>Closes a scan that did not finish. Already saved files are kept.</summary>
    Task AbortAsync(long scanId, ScanStatus status, CancellationToken cancellationToken = default);
}
