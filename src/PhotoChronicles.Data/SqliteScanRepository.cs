using System.Globalization;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Data;

public sealed class SqliteScanRepository(Database database) : SqliteRepository(database), IScanRepository
{
    private const string FinishScan = """
        UPDATE scans SET status = $status, completed_at = strftime('%Y-%m-%dT%H:%M:%SZ', 'now') WHERE id = $scan_id
        """;

    public async Task<long> StartAsync(string root, CancellationToken cancellationToken = default) =>
        (long)(await ExecuteAsync(
            "INSERT INTO scans (root_path) VALUES ($root) RETURNING id",
            cancellationToken,
            ("$root", root)))!;

    public async Task<IReadOnlyList<KnownFile>> GetKnownFilesAsync(
        string root,
        CancellationToken cancellationToken = default)
    {
        var files = await QueryAsync(
            """
            SELECT id, path, state = 'present' AS is_present, size_bytes, last_write_utc_ticks, sha256, metadata_version
            FROM files
            WHERE state IN ('present', 'missing')
            """,
            reader => new KnownFile(
                reader.Integer("id"),
                reader.Text("path"),
                reader.Integer("is_present") == 1,
                reader.Integer("size_bytes"),
                reader.Integer("last_write_utc_ticks"),
                reader.TextOrNull("sha256"),
                (int?)reader.IntegerOrNull("metadata_version")),
            cancellationToken);

        // Filtered here, because path case sensitivity depends on the operating system.
        return files.Where(file => PathRules.IsUnder(file.Path, root)).ToList();
    }

    public Task SaveAsync(
        long scanId,
        IReadOnlyCollection<ScannedFile> files,
        ScanProgress progress,
        CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                foreach (var file in files)
                {
                    await SaveFileAsync(transaction, scanId, file);
                }

                await transaction.ExecuteAsync(
                    """
                    UPDATE scans SET total_files = $total, scanned_files = $scanned, error_files = $errors
                    WHERE id = $scan_id
                    """,
                    ("$total", progress.TotalFiles),
                    ("$scanned", progress.ScannedFiles),
                    ("$errors", progress.ErrorFiles),
                    ("$scan_id", scanId));
            },
            cancellationToken);

    public Task CompleteAsync(
        long scanId,
        IReadOnlyCollection<long> missingFileIds,
        IReadOnlyDictionary<string, string?> videoByCompanion,
        CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                foreach (var (companion, video) in videoByCompanion)
                {
                    await transaction.ExecuteAsync(
                        """
                        UPDATE files
                        SET companion_of_id = (SELECT id FROM files WHERE path = $video AND state = 'present')
                        WHERE path = $companion AND state = 'present'
                        """,
                        ("$companion", companion),
                        ("$video", video));
                }

                foreach (var id in missingFileIds)
                {
                    await transaction.ExecuteAsync("UPDATE files SET state = 'missing' WHERE id = $id", ("$id", id));
                }

                await transaction.ExecuteAsync(
                    FinishScan,
                    ("$status", EnumText.Scan.ToText(ScanStatus.Completed)),
                    ("$scan_id", scanId));
            },
            cancellationToken);

    public Task AbortAsync(long scanId, ScanStatus status, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            FinishScan,
            cancellationToken,
            ("$status", EnumText.Scan.ToText(status)),
            ("$scan_id", scanId));

    private static async Task SaveFileAsync(Transaction transaction, long scanId, ScannedFile scanned)
    {
        const string insert = """
            INSERT INTO files (last_scan_id, path, file_name, kind, size_bytes, last_write_utc_ticks, sha256, scan_error)
            VALUES ($scan_id, $path, $file_name, $kind, $size, $ticks, $sha256, $error)
            """;

        const string update = """
            UPDATE files
            SET last_scan_id = $scan_id, path = $path, file_name = $file_name, kind = $kind, state = 'present',
                size_bytes = $size, last_write_utc_ticks = $ticks, sha256 = $sha256, scan_error = $error,
                companion_of_id = CASE WHEN $kind = 'companion' THEN companion_of_id END
            WHERE id = $id
            """;

        if (scanned.KnownId is { } id)
        {
            await ClearDataOfReplacedContentAsync(transaction, id, scanned.Sha256);
        }

        await transaction.ExecuteAsync(
            scanned.KnownId is null ? insert : update,
            ("$id", scanned.KnownId),
            ("$scan_id", scanId),
            ("$path", scanned.File.Path),
            ("$file_name", Path.GetFileName(scanned.File.Path)),
            ("$kind", EnumText.FileKind.ToText(scanned.File.Kind)),
            ("$size", scanned.File.SizeBytes),
            ("$ticks", scanned.File.LastWriteUtcTicks),
            ("$sha256", scanned.Sha256),
            ("$error", scanned.Error));

        if (scanned.Metadata is { } metadata)
        {
            await SaveMetadataAsync(transaction, scanned.File.Path, metadata);
        }
    }

    private static async Task SaveMetadataAsync(Transaction transaction, string path, MediaMetadata metadata)
    {
        await transaction.ExecuteAsync(
            "DELETE FROM file_dates WHERE file_id = (SELECT id FROM files WHERE path = $path AND state = 'present')",
            ("$path", path));

        foreach (var date in metadata.Dates)
        {
            await transaction.ExecuteAsync(
                """
                INSERT INTO file_dates (file_id, source, value, has_time)
                SELECT id, $source, $value, $has_time FROM files WHERE path = $path AND state = 'present'
                """,
                ("$path", path),
                ("$source", EnumText.Date.ToText(date.Source)),
                ("$value", ToText(date.Value)),
                ("$has_time", date.HasTime ? 1 : 0));
        }

        await transaction.ExecuteAsync(
            """
            UPDATE files
            SET date_best = CASE WHEN date_is_manual = 1 THEN date_best ELSE $date END,
                date_best_source = CASE WHEN date_is_manual = 1 THEN date_best_source ELSE $source END,
                latitude = $latitude, longitude = $longitude, width = $width, height = $height,
                device_make = $make, device_model = $model, metadata_version = $version
            WHERE path = $path AND state = 'present'
            """,
            ("$path", path),
            ("$date", metadata.BestDate is { } best ? ToText(best.Value) : null),
            ("$source", metadata.BestDate is { } chosen ? EnumText.Date.ToText(chosen.Source) : null),
            ("$latitude", metadata.Position?.Latitude),
            ("$longitude", metadata.Position?.Longitude),
            ("$width", metadata.Width),
            ("$height", metadata.Height),
            ("$make", metadata.Make),
            ("$model", metadata.Model),
            ("$version", FolderScanner.MetadataVersion));
    }

    private static string ToText(DateTime value) =>
        value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);

    // A formatted SD card reuses names, so the same path may now hold a completely different photo.
    private static async Task ClearDataOfReplacedContentAsync(Transaction transaction, long id, string? newSha256)
    {
        await transaction.ExecuteAsync(
            """
            DELETE FROM file_dates
            WHERE file_id = (SELECT id FROM files WHERE id = $id AND sha256 IS NOT $sha256)
            """,
            ("$id", id),
            ("$sha256", newSha256));

        await transaction.ExecuteAsync(
            """
            UPDATE files
            SET date_best = NULL, date_best_source = NULL, date_is_manual = 0, latitude = NULL, longitude = NULL,
                width = NULL, height = NULL, device_make = NULL, device_model = NULL, device_profile_id = NULL,
                calendar_event_id = NULL, target_path = NULL, target_path_override = NULL, plan_status = NULL,
                is_included = 1, metadata_version = NULL
            WHERE id = $id AND sha256 IS NOT $sha256
            """,
            ("$id", id),
            ("$sha256", newSha256));
    }
}
