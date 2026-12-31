using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Data;

public sealed class SqlitePlanRepository(Database database) : SqliteRepository(database), IPlanRepository
{
    // A date entered by the user is already correct, so the clock offset of the device does not apply to it.
    private const string ClockOffset = """
        CASE WHEN f.date_is_manual = 1 THEN 0 ELSE coalesce(d.clock_offset_seconds, 0) END AS clock_offset_seconds
        """;

    public async Task<IReadOnlyList<PlanItem>> GetPlanAsync(
        string sourceRoot,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            $"""
            SELECT f.id, f.file_name, f.path, f.kind, f.size_bytes, f.sha256, f.date_best, f.date_best_source,
                   f.device_model, f.latitude, f.longitude, f.plan_status, f.is_included, f.width, f.height,
                   coalesce(f.target_path_override, f.target_path) AS target_path,
                   d.alias, {ClockOffset},
                   e.title, e.location, f.folder_label
            FROM files f
            LEFT JOIN device_profiles d ON d.id = f.device_profile_id
            LEFT JOIN calendar_events e ON e.id = f.calendar_event_id
            WHERE f.state = 'present' AND f.kind <> 'companion' AND f.plan_status IS NOT NULL
            ORDER BY f.date_best, f.id
            """,
            Map,
            cancellationToken);

        // Filtered here, because path case sensitivity depends on the operating system.
        return items.Where(item => WorkFolders.IsSourceFile(item.SourcePath, sourceRoot)).ToList();
    }

    public async Task<IReadOnlyList<PlanInput>> GetInputsAsync(
        string sourceRoot,
        CancellationToken cancellationToken = default)
    {
        var rows = await QueryAsync(
            $"""
            SELECT f.id, f.path, f.file_name, f.date_best, f.sha256, f.companion_of_id, f.is_preferred,
                   f.latitude, f.longitude, d.alias, {ClockOffset}
            FROM files f
            LEFT JOIN device_profiles d ON d.id = f.device_profile_id
            WHERE f.state = 'present' AND f.sha256 IS NOT NULL
            ORDER BY f.path
            """,
            reader => (
                Path: reader.Text("path"),
                Input: new PlanInput(
                    reader.Integer("id"),
                    reader.Text("file_name"),
                    (ParseDate(reader.TextOrNull("date_best")) + ReadClockOffset(reader))?.DateTime,
                    reader.Text("sha256"),
                    reader.Text("alias"),
                    reader.IntegerOrNull("companion_of_id"),
                    reader.Integer("is_preferred") == 1,
                    reader.Text("path"),
                    Location: ReadLocation(reader))),
            cancellationToken);

        return rows.Where(row => WorkFolders.IsSourceFile(row.Path, sourceRoot)).Select(row => row.Input).ToList();
    }

    public async Task<IReadOnlySet<string>> GetArchivedHashesAsync(
        string targetRoot,
        CancellationToken cancellationToken = default)
    {
        var files = await QueryAsync(
            "SELECT path, sha256 FROM files WHERE state = 'present' AND sha256 IS NOT NULL",
            reader => (Path: reader.Text("path"), Sha256: reader.Text("sha256")),
            cancellationToken);

        // The user may have deleted the archive by hand, and then its files must be copied again.
        return files
            .Where(file => PathRules.IsUnder(file.Path, targetRoot) && File.Exists(file.Path))
            .Select(file => file.Sha256)
            .ToHashSet();
    }

    public Task SaveAsync(IReadOnlyCollection<PlanDecision> decisions, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                foreach (var decision in decisions)
                {
                    await transaction.ExecuteAsync(
                        """
                        UPDATE files SET target_path = $target, plan_status = $status, calendar_event_id = $event,
                            folder_label = $label
                        WHERE id = $id AND (target_path IS NOT $target OR plan_status IS NOT $status
                            OR calendar_event_id IS NOT $event OR folder_label IS NOT $label)
                        """,
                        ("$id", decision.Id),
                        ("$target", decision.TargetPath),
                        ("$event", decision.EventId),
                        ("$label", decision.Label),
                        ("$status", EnumText.Status.ToText(decision.Status)));
                }
            },
            cancellationToken);

    public Task SetIncludedAsync(IReadOnlyCollection<long> fileIds, bool isIncluded, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            "UPDATE files SET is_included = $included WHERE id IN (SELECT value FROM json_each($ids))",
            cancellationToken,
            ("$included", isIncluded ? 1 : 0),
            ("$ids", JsonSerializer.Serialize(fileIds)));

    public Task SetPreferredAsync(long fileId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            """
            UPDATE files SET is_preferred = (id = $id)
            WHERE sha256 = (SELECT sha256 FROM files WHERE id = $id)
            """,
            cancellationToken,
            ("$id", fileId));

    public Task<IReadOnlyList<DateCandidate>> GetDatesAsync(long fileId, CancellationToken cancellationToken = default) =>
        QueryAsync(
            "SELECT source, value, has_time FROM file_dates WHERE file_id = $id ORDER BY value, source",
            reader => new DateCandidate(
                EnumText.Date.ToValue(reader.Text("source")),
                DateTime.Parse(reader.Text("value"), CultureInfo.InvariantCulture),
                reader.Integer("has_time") == 1),
            cancellationToken,
            ("$id", fileId));

    public Task SetDateAsync(long fileId, DateCandidate? date, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            "UPDATE files SET date_best = $date, date_best_source = $source, date_is_manual = $manual WHERE id = $id",
            cancellationToken,
            ("$date", date is null ? null : DateColumn.ToText(date.Value)),
            ("$source", date is null ? null : EnumText.Date.ToText(date.Source)),
            ("$manual", date?.Source == DateSource.Manual ? 1 : 0),
            ("$id", fileId));

    private static PlanItem Map(SqliteDataReader reader)
    {
        var clockOffset = ReadClockOffset(reader);

        return new PlanItem(
            reader.Integer("id"),
            reader.Text("file_name"),
            reader.Text("path"),
            EnumText.Media.ToValue(reader.Text("kind")),
            reader.Integer("size_bytes"),
            reader.Text("sha256"),
            ParseDate(reader.TextOrNull("date_best")) + clockOffset,
            reader.TextOrNull("date_best_source") is { } source ? EnumText.Date.ToValue(source) : null,
            reader.Text("alias"),
            reader.Text("device_model"),
            reader.TextOrNull("folder_label") ?? EventNaming.DisplayName(reader.TextOrNull("location"), reader.TextOrNull("title")),
            reader.Text("target_path"),
            EnumText.Status.ToValue(reader.Text("plan_status")),
            reader.Integer("is_included") == 1,
            ReadLocation(reader),
            clockOffset,
            (int?)reader.IntegerOrNull("width"),
            (int?)reader.IntegerOrNull("height"));
    }

    private static GeoPoint? ReadLocation(SqliteDataReader reader) =>
        reader.RealOrNull("latitude") is { } latitude && reader.RealOrNull("longitude") is { } longitude
            ? new GeoPoint(latitude, longitude)
            : null;

    private static TimeSpan ReadClockOffset(SqliteDataReader reader) =>
        TimeSpan.FromSeconds(reader.Integer("clock_offset_seconds"));

    // The database keeps camera-local time without a zone, so the zero offset here carries no meaning.
    private static DateTimeOffset? ParseDate(string? text) =>
        text is null
            ? null
            : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
