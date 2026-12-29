using System.Globalization;
using Microsoft.Data.Sqlite;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data;

public sealed class SqliteCalendarRepository(Database database) : SqliteRepository(database), ICalendarRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    public Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT e.id, e.start_date, e.end_date, e.start_time, e.end_time, e.title, e.location, e.note, e.kind,
                   (SELECT count(*) FROM files f
                    WHERE f.calendar_event_id = e.id AND f.state = 'present') AS file_count
            FROM calendar_events e
            WHERE e.start_date <= $to AND e.end_date >= $from
            ORDER BY e.start_date, e.start_time, e.id
            """,
            Map,
            cancellationToken,
            ("$from", Text(from)),
            ("$to", Text(to)));

    public async Task<long> SaveAsync(CalendarEntry entry, CancellationToken cancellationToken = default)
    {
        const string insert = """
            INSERT INTO calendar_events (start_date, end_date, start_time, end_time, title, location, note, kind)
            VALUES ($start_date, $end_date, $start_time, $end_time, $title, $location, $note, $kind)
            RETURNING id
            """;

        // GPS and source are left out on purpose: editing the form must not erase them.
        const string update = """
            UPDATE calendar_events
            SET start_date = $start_date, end_date = $end_date, start_time = $start_time, end_time = $end_time,
                title = $title, location = $location, note = $note, kind = $kind,
                updated_at = strftime('%Y-%m-%dT%H:%M:%SZ', 'now')
            WHERE id = $id
            RETURNING id
            """;

        var savedId = await ExecuteAsync(
            entry.Id == 0 ? insert : update,
            cancellationToken,
            ("$id", entry.Id),
            ("$start_date", Text(entry.FirstDay)),
            ("$end_date", Text(entry.LastDay)),
            ("$start_time", Text(entry.StartTime)),
            ("$end_time", Text(entry.EndTime)),
            ("$title", NullIfBlank(entry.Title)),
            ("$location", NullIfBlank(entry.Location)),
            ("$note", NullIfBlank(entry.Note)),
            ("$kind", EnumText.EntryKind.ToText(entry.Kind)));

        return savedId is long id
            ? id
            : throw new InvalidOperationException($"Calendar entry {entry.Id} no longer exists.");
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default) =>
        ExecuteAsync("DELETE FROM calendar_events WHERE id = $id", cancellationToken, ("$id", id));

    private static CalendarEntry Map(SqliteDataReader reader) => new(
        reader.Integer("id"),
        ParseDate(reader.Text("start_date")),
        ParseDate(reader.Text("end_date")),
        ParseTime(reader.TextOrNull("start_time")),
        ParseTime(reader.TextOrNull("end_time")),
        reader.Text("title"),
        reader.Text("location"),
        reader.TextOrNull("note"),
        EnumText.EntryKind.ToValue(reader.Text("kind")),
        (int)reader.Integer("file_count"));

    private static string Text(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string? Text(TimeOnly? time) => time?.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private static DateOnly ParseDate(string text) =>
        DateOnly.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);

    private static TimeOnly? ParseTime(string? text) =>
        text is null ? null : TimeOnly.ParseExact(text, TimeFormat, CultureInfo.InvariantCulture);

    private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
