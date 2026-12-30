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

    public async Task<IReadOnlyCollection<string>> GetKeptAsync(CancellationToken cancellationToken = default) =>
        await QueryAsync("SELECT folder FROM kept_folders", reader => reader.Text("folder"), cancellationToken);

    public Task SetKeptAsync(string folder, bool isKept, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            isKept
                ? "INSERT INTO kept_folders (folder) VALUES ($folder) ON CONFLICT (folder) DO NOTHING"
                : "DELETE FROM kept_folders WHERE folder = $folder",
            cancellationToken,
            ("$folder", folder));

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
