using Microsoft.Data.Sqlite;

namespace PhotoChronicles.Data;

/// <summary>
/// Shared skeleton of all SQLite repositories: open a connection, bind parameters, run, map rows.
/// Derived classes supply only their SQL and row mapping.
/// </summary>
public abstract class SqliteRepository(Database database)
{
    protected async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Func<SqliteDataReader, T> map,
        CancellationToken cancellationToken,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = database.Open();
        await using var command = CreateCommand(connection, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    /// <summary>Runs a statement and returns the first column of the first row, or null when there is none.</summary>
    protected async Task<object?> ExecuteAsync(
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = database.Open();
        await using var command = CreateCommand(connection, sql, parameters);
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    /// <summary>Runs all statements of the action in one transaction: either all of them apply or none.</summary>
    protected async Task InTransactionAsync(Func<Transaction, Task> action, CancellationToken cancellationToken)
    {
        await using var connection = database.Open();
        await using var transaction = connection.BeginTransaction(deferred: false);
        await action(new Transaction(connection, transaction, cancellationToken));
        await transaction.CommitAsync(cancellationToken);
    }

    protected sealed class Transaction(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CancellationToken cancellationToken)
    {
        public async Task ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
        {
            await using var command = CreateCommand(connection, sql, parameters);
            command.Transaction = transaction;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static SqliteCommand CreateCommand(
        SqliteConnection connection,
        string sql,
        (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }
}
