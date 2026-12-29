using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Data;

public sealed class SqliteFolderNameRepository(Database database) : SqliteRepository(database), IFolderNameRepository
{
    public async Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QueryAsync(
            "SELECT folder, name FROM folder_names",
            reader => KeyValuePair.Create(reader.Text("folder"), reader.Text("name")),
            cancellationToken);
        return rows.ToDictionary();
    }

    public Task SetAsync(string folder, string? name, CancellationToken cancellationToken = default) =>
        name is null
            ? ExecuteAsync("DELETE FROM folder_names WHERE folder = $folder", cancellationToken, ("$folder", folder))
            : ExecuteAsync(
                """
                INSERT INTO folder_names (folder, name) VALUES ($folder, $name)
                ON CONFLICT (folder) DO UPDATE SET name = excluded.name
                """,
                cancellationToken,
                ("$folder", folder),
                ("$name", name.Trim()));
}
