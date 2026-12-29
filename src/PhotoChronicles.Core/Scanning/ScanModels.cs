using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Scanning;

public enum ScannedFileKind
{
    Photo,
    Video,
    Companion,
}

public enum ScanStatus
{
    Running,
    Completed,
    Cancelled,
    Failed,
}

/// <summary>A media file found on disk, before hashing.</summary>
public sealed record DiscoveredFile(string Path, ScannedFileKind Kind, long SizeBytes, long LastWriteUtcTicks);

public sealed record DiscoveryResult(
    IReadOnlyList<DiscoveredFile> Files,
    IReadOnlyList<string> UnreadableFiles,
    IReadOnlyList<string> UnreadableDirectories);

/// <summary>A file already stored in the database.</summary>
public sealed record KnownFile(
    long Id,
    string Path,
    bool IsPresent,
    long SizeBytes,
    long LastWriteUtcTicks,
    string? Sha256,
    int? MetadataVersion);

/// <summary>
/// A file ready to be saved. KnownId is null for new files; Sha256 is null when Error is set.
/// Metadata is null when it was not read this time; the stored values then stay.
/// </summary>
public sealed record ScannedFile(
    long? KnownId,
    DiscoveredFile File,
    string? Sha256,
    string? Error,
    MediaMetadata? Metadata = null);

public sealed record ScanProgress(int TotalFiles, int ScannedFiles, int ErrorFiles);

public sealed record ScanResult(
    long ScanId,
    int TotalFiles,
    int HashedFiles,
    int UnchangedFiles,
    int ErrorFiles,
    int MissingFiles,
    IReadOnlyList<string> UnreadableDirectories);
