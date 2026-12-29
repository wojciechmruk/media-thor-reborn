using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data;

/// <summary>
/// Local SQLite database file. Do not keep it on a network share (NAS): WAL mode does not work there.
/// </summary>
public sealed class Database
{
    public const string PathEnvironmentVariable = "PHOTOCHRONICLES_DB";

    private readonly string _path;
    private readonly string _connectionString;

    public Database(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _path = Path.GetFullPath(path);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            ForeignKeys = true,
        }.ToString();
    }

    /// <summary>Path from the environment variable, or library.db in the user's local application data.</summary>
    public static string ResolvePath() =>
        Environment.GetEnvironmentVariable(PathEnvironmentVariable) is { Length: > 0 } path
            ? path
            : Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData,
                    Environment.SpecialFolderOption.Create),
                "PhotoChronicles",
                "library.db");

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Creates the database or upgrades it to the latest version. Safe to call on every start.</summary>
    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        using var connection = Open();
        using (var command = connection.CreateCommand())
        {
            // WAL mode is persisted in the database file, so setting it once is enough.
            command.CommandText = "PRAGMA journal_mode = WAL;";
            command.ExecuteNonQuery();
        }

        Migrator.Migrate(connection, Migration.LoadEmbedded());
    }
}
