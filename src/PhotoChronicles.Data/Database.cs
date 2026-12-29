using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data;

/// <summary>
/// Local SQLite database file. Do not keep it on a network share (NAS): WAL mode does not work there.
/// </summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
        }.ToString();
    }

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
