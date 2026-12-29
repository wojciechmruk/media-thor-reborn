using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data.Tests;

/// <summary>Gives every test its own initialized database file and removes it afterwards.</summary>
public abstract class DatabaseTest : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pc-data-tests-").FullName;

    protected DatabaseTest()
    {
        Database = new Database(Path.Combine(_dir, "nested", "library.db"));
        Database.Initialize();
        Connection = Database.Open();
    }

    protected Database Database { get; }

    protected SqliteConnection Connection { get; }

    public void Dispose()
    {
        Connection.Dispose();
        SqliteConnection.ClearPool(Connection);
        Directory.Delete(_dir, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    protected object? Scalar(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
