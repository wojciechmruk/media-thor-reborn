-- Sorted files can now be moved instead of copied. SQLite cannot change a CHECK, so both tables are rebuilt.
-- Undo depends only on the entries of a session, so old sessions stay correct as 'move'.
CREATE TEMP TABLE old_sessions AS SELECT * FROM execute_sessions;
CREATE TEMP TABLE old_log AS SELECT * FROM action_log;
DROP TABLE action_log;
DROP TABLE execute_sessions;

CREATE TABLE execute_sessions (
    id           INTEGER PRIMARY KEY,
    mode         TEXT    NOT NULL CHECK (mode IN ('copy', 'move')),
    source_root  TEXT    NOT NULL,
    target_root  TEXT    NOT NULL,
    status       TEXT    NOT NULL DEFAULT 'running'
                 CHECK (status IN ('running', 'completed', 'cancelled', 'failed', 'undone', 'partially_undone')),
    total_files  INTEGER NOT NULL DEFAULT 0,
    started_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT
) STRICT;

CREATE TABLE action_log (
    id           INTEGER PRIMARY KEY,
    session_id   INTEGER NOT NULL REFERENCES execute_sessions (id) ON DELETE RESTRICT,
    file_id      INTEGER REFERENCES files (id) ON DELETE SET NULL,
    action       TEXT    NOT NULL CHECK (action IN ('copy', 'move', 'set_aside')),
    status       TEXT    NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'done', 'failed', 'undone')),
    from_path    TEXT    NOT NULL,
    to_path      TEXT    NOT NULL,
    sha256       TEXT    NOT NULL,
    error        TEXT,
    created_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT
) STRICT;

INSERT INTO execute_sessions (id, mode, source_root, target_root, status, total_files, started_at, completed_at)
SELECT id, CASE mode WHEN 'copy' THEN 'copy' ELSE 'move' END, source_root, target_root, status, total_files, started_at, completed_at
FROM old_sessions;

INSERT INTO action_log (id, session_id, file_id, action, status, from_path, to_path, sha256, error, created_at, completed_at)
SELECT id, session_id, file_id, action, status, from_path, to_path, sha256, error, created_at, completed_at
FROM old_log;

DROP TABLE old_log;
DROP TABLE old_sessions;

CREATE INDEX ix_action_log_session ON action_log (session_id, id);
CREATE INDEX ix_action_log_file ON action_log (file_id);
