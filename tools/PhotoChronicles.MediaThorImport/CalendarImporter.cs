using System.Globalization;
using Microsoft.Data.Sqlite;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Data;

namespace PhotoChronicles.MediaThorImport;

/// <summary>Reads the calendar of MediaThor v2 and stores converted events, all of them or none.</summary>
public sealed class CalendarImporter(Database database) : SqliteRepository(database)
{
    private const string DateFormat = "yyyy-MM-dd";

    public static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }

    public static IReadOnlyList<OldEvent> Read(SqliteConnection old)
    {
        using var command = old.CreateCommand();
        command.CommandText = """
            SELECT date_from, coalesce(date_to, date_from), coalesce(event_name, ''), coalesce(location_text, ''),
                   coalesce(description, '')
            FROM calendar_events
            WHERE status = 'confirmed'
            ORDER BY date_from, id
            """;
        using var reader = command.ExecuteReader();
        var events = new List<OldEvent>();
        while (reader.Read())
        {
            events.Add(new OldEvent(
                Day(reader.GetString(0)), Day(reader.GetString(1)), reader.GetString(2), reader.GetString(3), reader.GetString(4)));
        }

        return events;
    }

    public async Task<bool> HasImportedAsync(CancellationToken cancellationToken = default) =>
        await ExecuteAsync("SELECT 1 FROM calendar_events WHERE source = 'import' LIMIT 1", cancellationToken) is not null;

    public Task SaveAsync(IReadOnlyList<CalendarEntry> entries, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                foreach (var entry in entries)
                {
                    await transaction.ExecuteAsync(
                        """
                        INSERT INTO calendar_events (start_date, end_date, title, location, note, kind, source)
                        VALUES ($start, $end, nullif($title, ''), nullif($location, ''), $note, 'approved', 'import')
                        """,
                        ("$start", Text(entry.FirstDay)),
                        ("$end", Text(entry.LastDay)),
                        ("$title", entry.Title),
                        ("$location", entry.Location),
                        ("$note", entry.Note));
                }
            },
            cancellationToken);

    private static DateOnly Day(string text) => DateOnly.ParseExact(text[..10], DateFormat, CultureInfo.InvariantCulture);

    private static string Text(DateOnly day) => day.ToString(DateFormat, CultureInfo.InvariantCulture);
}
