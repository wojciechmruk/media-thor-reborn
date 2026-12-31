using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data.Tests;

public sealed class SchemaTests : DatabaseTest
{
    private const string HashA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public void Initialize_EmptyDatabase_CreatesAllTables()
    {
        using var command = Connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name";
        using var reader = command.ExecuteReader();
        var tables = new List<string>();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }

        Assert.Equal(
            ["action_log", "calendar_events", "device_profiles", "execute_sessions", "file_dates",
             "files", "folder_names", "geocode_cache", "kept_folders", "recent_folders", "scans", "settings", "unknown_devices"],
            tables);
        Assert.Equal("wal", Scalar("PRAGMA journal_mode"));
    }

    [Fact]
    public void Initialize_SecondRun_KeepsData()
    {
        AddFile("/a.jpg");

        Database.Initialize();

        Assert.Equal(1L, Scalar("SELECT count(*) FROM files"));
    }

    [Fact]
    public void Migrate_DatabaseNewerThanApp_Throws()
    {
        Execute("PRAGMA user_version = 999");

        Assert.Throws<InvalidOperationException>(Database.Initialize);
    }

    [Fact]
    public void Migrate_FailingMigration_RollsBackEverything()
    {
        var before = Scalar("PRAGMA user_version");

        Assert.Throws<SqliteException>(() => Migrator.Migrate(Connection,
        [
            new Migration(1000, "ok", "CREATE TABLE extra (id INTEGER);"),
            new Migration(1001, "broken", "CREATE TABLE broken (;"),
        ]));

        Assert.Equal(before, Scalar("PRAGMA user_version"));
        Assert.Equal(0L, Scalar("SELECT count(*) FROM sqlite_master WHERE name = 'extra'"));
    }

    [Fact]
    public void Files_SameHashUnderManyPaths_IsAllowed()
    {
        AddFile("/a.jpg", HashA);
        AddFile("/kopia/a.jpg", HashA);

        Assert.Equal(2L, Scalar($"SELECT count(*) FROM files WHERE sha256 = '{HashA}'"));
    }

    [Fact]
    public void Files_SamePath_IsUniqueOnlyWhilePresent()
    {
        AddFile("/DCIM/IMG_0001.jpg");
        AssertRejected(() => AddFile("/DCIM/IMG_0001.jpg"));

        Execute("UPDATE files SET state = 'removed'");
        AddFile("/DCIM/IMG_0001.jpg");
    }

    [Theory]
    [InlineData("d41d8cd98f00b204e9800998ecf8427e")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Files_HashThatIsNotLowercaseSha256_IsRejected(string hash) =>
        AssertRejected(() => AddFile("/a.jpg", hash));

    [Theory]
    [InlineData("'2026-12-05', '2026-12-05', NULL, NULL", true)]
    [InlineData("'2026-12-20', '2026-12-24', '18:00', '09:00'", true)]
    [InlineData("'2026-12-27', '2026-12-27', '08:00', '14:30'", true)]
    [InlineData("'2026-12-27', '2026-12-27', '14:30', '08:00'", false)]
    [InlineData("'2026-12-24', '2026-12-20', NULL, NULL", false)]
    [InlineData("'2026-02-30', '2026-03-02', NULL, NULL", false)]
    [InlineData("'27.12.2026', '27.12.2026', NULL, NULL", false)]
    [InlineData("'2026-12-27', '2026-12-27', '8:00', NULL", false)]
    public void CalendarEvents_ValidateDatesAndTimes(string values, bool valid)
    {
        var insert = () => Execute(
            $"INSERT INTO calendar_events (start_date, end_date, start_time, end_time) VALUES ({values})");

        if (valid)
        {
            insert();
        }
        else
        {
            AssertRejected(insert);
        }
    }

    [Fact]
    public void DeletingCalendarEvent_KeepsFile()
    {
        AddFile("/a.jpg");
        Execute("INSERT INTO calendar_events (id, start_date, end_date) VALUES (7, '2026-12-05', '2026-12-05')");
        Execute("UPDATE files SET calendar_event_id = 7");

        Execute("DELETE FROM calendar_events");

        Assert.Equal(1L, Scalar("SELECT count(*) FROM files WHERE calendar_event_id IS NULL"));
    }

    [Fact]
    public void Migrate_SessionsOfOlderVersion_AreKept()
    {
        using var old = new SqliteConnection("Data Source=:memory:");
        old.Open();
        var migrations = Migration.LoadEmbedded();
        Migrator.Migrate(old, migrations.Where(migration => migration.Version < 8).ToList());
        Run("""
            INSERT INTO execute_sessions (id, mode, source_root, target_root) VALUES (5, 'set_aside', '/s', '/t');
            INSERT INTO action_log (id, session_id, action, status, from_path, to_path, sha256)
            VALUES (7, 5, 'set_aside', 'done', '/s/a', '/o/a', 'x');
            """);

        Migrator.Migrate(old, migrations);

        Assert.Equal("move set_aside done /s/a", Run("""
            SELECT s.mode || ' ' || a.action || ' ' || a.status || ' ' || a.from_path
            FROM action_log a JOIN execute_sessions s ON s.id = a.session_id WHERE a.id = 7
            """));

        object? Run(string sql)
        {
            using var command = old.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }
    }

    [Fact]
    public void ActionLog_ProtectsSessionHistory()
    {
        AddFile("/a.jpg", HashA);
        Execute("INSERT INTO execute_sessions (id, mode, source_root, target_root) VALUES (1, 'move', '/zdjecia', '/archiwum')");
        Execute($"""
            INSERT INTO action_log (session_id, file_id, action, from_path, to_path, sha256)
            VALUES (1, (SELECT id FROM files), 'copy', '/a.jpg', '/archiwum/a.jpg', '{HashA}')
            """);

        AssertRejected(() => Execute("DELETE FROM execute_sessions"));
        Execute("DELETE FROM files");

        Assert.Equal("pending", Scalar("SELECT status FROM action_log WHERE file_id IS NULL"));
    }

    private void AddFile(string path, string? hash = null)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = """
            INSERT INTO files (path, file_name, kind, size_bytes, last_write_utc_ticks, sha256)
            VALUES ($path, $name, 'photo', 1, 1, $hash)
            """;
        command.Parameters.AddWithValue("$path", path);
        command.Parameters.AddWithValue("$name", Path.GetFileName(path));
        command.Parameters.AddWithValue("$hash", (object?)hash ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    private static void AssertRejected(Action action)
    {
        const int sqliteConstraint = 19;
        Assert.Equal(sqliteConstraint, Assert.Throws<SqliteException>(action).SqliteErrorCode);
    }
}
