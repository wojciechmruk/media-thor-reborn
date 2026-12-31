using System.Globalization;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Data;

public sealed class SqliteExecutionRepository(Database database) : SqliteRepository(database), IExecutionRepository
{
    private const string CloseAction = """
        UPDATE action_log
        SET status = $status, error = $error, completed_at = strftime('%Y-%m-%dT%H:%M:%SZ', 'now')
        WHERE id = $id
        """;

    // A row left by a file deleted outside of the app would block the path.
    private const string FreePath = "UPDATE files SET state = 'missing' WHERE path = $path AND state = 'present'";

    public async Task<IReadOnlyList<ExecutionItem>> GetItemsAsync(
        string sourceRoot, CancellationToken cancellationToken = default)
    {
        var items = await QueryAsync(
            """
            SELECT id, path, sha256, size_bytes, last_write_utc_ticks, target_path, plan_status, is_included, companion_of_id
            FROM files
            WHERE state = 'present' AND sha256 IS NOT NULL AND plan_status IS NOT NULL
            ORDER BY path
            """,
            reader => new ExecutionItem(
                reader.Integer("id"),
                reader.Text("path"),
                reader.Text("sha256"),
                reader.Integer("size_bytes"),
                reader.Integer("last_write_utc_ticks"),
                reader.TextOrNull("target_path"),
                EnumText.Status.ToValue(reader.Text("plan_status")),
                reader.Integer("is_included") == 1,
                reader.IntegerOrNull("companion_of_id")),
            cancellationToken);
        return items.Where(item => WorkFolders.IsSourceFile(item.Path, sourceRoot)).ToList();
    }

    public async Task<long> StartSessionAsync(
        ExecutionMode mode, string sourceRoot, string targetRoot, int totalFiles, CancellationToken cancellationToken = default) =>
        (long)(await ExecuteAsync(
            """
            INSERT INTO execute_sessions (mode, source_root, target_root, total_files)
            VALUES ($mode, $source, $target, $total) RETURNING id
            """,
            cancellationToken,
            ("$mode", EnumText.Mode.ToText(mode)),
            ("$source", sourceRoot),
            ("$target", targetRoot),
            ("$total", totalFiles)))!;

    public Task FinishSessionAsync(long sessionId, SessionStatus status, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            """
            UPDATE execute_sessions SET status = $status, completed_at = strftime('%Y-%m-%dT%H:%M:%SZ', 'now')
            WHERE id = $id
            """,
            cancellationToken,
            ("$status", EnumText.Session.ToText(status)),
            ("$id", sessionId));

    public async Task<SessionInfo?> GetLastSessionAsync(CancellationToken cancellationToken = default) =>
        (await QueryAsync(
            """
            SELECT s.id, s.mode, s.status, s.started_at, s.source_root, s.target_root,
                   (SELECT count(*) FROM action_log a
                    WHERE a.session_id = s.id AND a.action IN ('copy', 'move') AND a.status = 'done') AS sorted
            FROM execute_sessions s
            WHERE s.status <> 'undone' AND EXISTS (SELECT 1 FROM action_log a WHERE a.session_id = s.id)
            ORDER BY s.id DESC
            LIMIT 1
            """,
            reader => new SessionInfo(
                reader.Integer("id"),
                EnumText.Mode.ToValue(reader.Text("mode")),
                EnumText.Session.ToValue(reader.Text("status")),
                DateTime.Parse(
                    reader.Text("started_at"), CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                reader.Text("source_root"),
                reader.Text("target_root"),
                (int)reader.Integer("sorted")),
            cancellationToken)).SingleOrDefault();

    public async Task<FileAction> BeginActionAsync(
        long sessionId, FileActionKind kind, ExecutionItem item, string to, CancellationToken cancellationToken = default)
    {
        var id = (long)(await ExecuteAsync(
            """
            INSERT INTO action_log (session_id, file_id, action, from_path, to_path, sha256)
            VALUES ($session, $file, $action, $from, $to, $sha256) RETURNING id
            """,
            cancellationToken,
            ("$session", sessionId),
            ("$file", item.Id),
            ("$action", EnumText.Action.ToText(kind)),
            ("$from", item.Path),
            ("$to", to),
            ("$sha256", item.Sha256)))!;
        return new FileAction(id, item.Id, kind, item.Path, to, item.Sha256);
    }

    public Task CompleteActionAsync(FileAction action, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                await transaction.ExecuteAsync(CloseAction, ("$status", "done"), ("$error", null), ("$id", action.Id));
                await transaction.ExecuteAsync(FreePath, ("$path", action.To));
                if (action.Kind == FileActionKind.Copy)
                {
                    await AddCopyAsync(transaction, action);
                }
                else
                {
                    await SetPathAsync(transaction, action.FileId, action.To);
                }
            },
            cancellationToken);

    public Task FailActionAsync(FileAction action, string error, CancellationToken cancellationToken = default) =>
        ExecuteAsync(CloseAction, cancellationToken, ("$status", "failed"), ("$error", error), ("$id", action.Id));

    public Task<IReadOnlyList<FileAction>> GetActionsToUndoAsync(
        long sessionId, CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT id, coalesce(file_id, 0) AS file_id, action, from_path, to_path, sha256
            FROM action_log
            WHERE session_id = $session AND status IN ('done', 'pending')
            ORDER BY id DESC
            """,
            reader => new FileAction(
                reader.Integer("id"),
                reader.Integer("file_id"),
                EnumText.Action.ToValue(reader.Text("action")),
                reader.Text("from_path"),
                reader.Text("to_path"),
                reader.Text("sha256")),
            cancellationToken,
            ("$session", sessionId));

    public Task CompleteUndoAsync(FileAction action, CancellationToken cancellationToken = default) =>
        InTransactionAsync(
            async transaction =>
            {
                await transaction.ExecuteAsync(CloseAction, ("$status", "undone"), ("$error", null), ("$id", action.Id));
                if (action.Kind == FileActionKind.Copy)
                {
                    await transaction.ExecuteAsync(
                        "DELETE FROM files WHERE path = $path AND sha256 = $sha256",
                        ("$path", action.To),
                        ("$sha256", action.Sha256));
                }
                else
                {
                    await transaction.ExecuteAsync(
                        FreePath + " AND id <> $id", ("$path", action.From), ("$id", action.FileId));
                    await SetPathAsync(transaction, action.FileId, action.From);
                }
            },
            cancellationToken);

    private static Task SetPathAsync(Transaction transaction, long fileId, string path) =>
        transaction.ExecuteAsync(
            "UPDATE files SET path = $path, file_name = $name, state = 'present' WHERE id = $id",
            ("$path", path),
            ("$name", Path.GetFileName(path)),
            ("$id", fileId));

    // The copy inherits what is known about the original, above all a date set by the user.
    private static Task AddCopyAsync(Transaction transaction, FileAction action) =>
        transaction.ExecuteAsync(
            """
            INSERT INTO files (path, file_name, kind, size_bytes, last_write_utc_ticks, sha256, date_best,
                               date_best_source, date_is_manual, latitude, longitude, width, height,
                               device_make, device_model, device_profile_id, calendar_event_id)
            SELECT $path, $name, kind, size_bytes, last_write_utc_ticks, sha256, date_best,
                   date_best_source, date_is_manual, latitude, longitude, width, height,
                   device_make, device_model, device_profile_id, calendar_event_id
            FROM files WHERE id = $id
            """,
            ("$path", action.To),
            ("$name", Path.GetFileName(action.To)),
            ("$id", action.FileId));
}
