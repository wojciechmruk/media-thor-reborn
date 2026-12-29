using System.Globalization;
using Microsoft.Data.Sqlite;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data;

public sealed class SqlitePlanRepository(Database database) : SqliteRepository(database), IPlanRepository
{
    public Task<IReadOnlyList<PlanItem>> GetPlanAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT f.id, f.file_name, f.path, f.kind, f.size_bytes, f.sha256, f.date_best, f.date_best_source,
                   f.device_model, f.latitude, f.longitude, f.plan_status, f.is_included,
                   coalesce(f.target_path_override, f.target_path) AS target_path,
                   d.alias, coalesce(d.clock_offset_seconds, 0) AS clock_offset_seconds,
                   e.title, e.location
            FROM files f
            LEFT JOIN device_profiles d ON d.id = f.device_profile_id
            LEFT JOIN calendar_events e ON e.id = f.calendar_event_id
            WHERE f.state = 'present' AND f.kind <> 'companion' AND f.plan_status IS NOT NULL
            ORDER BY f.date_best, f.id
            """,
            Map,
            cancellationToken);

    private static PlanItem Map(SqliteDataReader reader)
    {
        var clockOffset = TimeSpan.FromSeconds(reader.Integer("clock_offset_seconds"));

        return new PlanItem(
            reader.Integer("id"),
            reader.Text("file_name"),
            reader.Text("path"),
            EnumText.Media.ToValue(reader.Text("kind")),
            reader.Integer("size_bytes"),
            reader.Text("sha256"),
            ParseDate(reader.TextOrNull("date_best")) + clockOffset,
            reader.Text("date_best_source"),
            reader.Text("alias"),
            reader.Text("device_model"),
            EventNaming.DisplayName(reader.TextOrNull("location"), reader.TextOrNull("title")),
            reader.Text("target_path"),
            EnumText.Status.ToValue(reader.Text("plan_status")),
            reader.Integer("is_included") == 1,
            reader.RealOrNull("latitude") is { } latitude && reader.RealOrNull("longitude") is { } longitude
                ? new GeoPoint(latitude, longitude)
                : null,
            clockOffset);
    }

    // The database keeps camera-local time without a zone, so the zero offset here carries no meaning.
    private static DateTimeOffset? ParseDate(string? text) =>
        text is null
            ? null
            : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
