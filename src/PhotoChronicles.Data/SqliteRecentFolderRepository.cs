using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Data;

public sealed class SqliteRecentFolderRepository(Database database) : SqliteRepository(database), IRecentFolderRepository
{
    private const int Limit = 10;

    public Task<IReadOnlyList<string>> GetAsync(FolderRole role, CancellationToken cancellationToken = default) =>
        QueryAsync(
            "SELECT path FROM recent_folders WHERE role = $role ORDER BY id DESC",
            reader => reader.Text("path"),
            cancellationToken,
            ("$role", EnumText.Folder.ToText(role)));

    public Task AddAsync(FolderRole role, string path, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                var roleText = EnumText.Folder.ToText(role);

                // The new id is taken before the old row is gone, so it is always the highest.
                await transaction.ExecuteAsync(
                    """
                    INSERT OR REPLACE INTO recent_folders (id, role, path)
                    SELECT coalesce(max(id), 0) + 1, $role, $path FROM recent_folders
                    """,
                    ("$role", roleText),
                    ("$path", path));
                await transaction.ExecuteAsync(
                    """
                    DELETE FROM recent_folders
                    WHERE role = $role AND id NOT IN
                        (SELECT id FROM recent_folders WHERE role = $role ORDER BY id DESC LIMIT $limit)
                    """,
                    ("$role", roleText),
                    ("$limit", Limit));
            },
            cancellationToken);
}
