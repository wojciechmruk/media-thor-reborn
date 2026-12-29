using System.Globalization;
using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data;

/// <summary>Applies missing migrations. The version number is stored in PRAGMA user_version.</summary>
public static class Migrator
{
    public static void Migrate(SqliteConnection connection, IReadOnlyList<Migration> migrations)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(migrations);

        // One transaction holding the write lock: either all migrations apply or none.
        using var transaction = connection.BeginTransaction(deferred: false);

        var current = GetVersion(connection, transaction);
        var latest = migrations.Count == 0 ? 0 : migrations.Max(migration => migration.Version);
        if (current > latest)
        {
            throw new InvalidOperationException(
                $"Database version is {current}, but this app only supports up to {latest}. Update the app.");
        }

        foreach (var migration in migrations.Where(m => m.Version > current).OrderBy(m => m.Version))
        {
            Execute(connection, transaction, migration.Sql);
            Execute(
                connection,
                transaction,
                string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {migration.Version};"));
        }

        transaction.Commit();
    }

    private static int GetVersion(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
