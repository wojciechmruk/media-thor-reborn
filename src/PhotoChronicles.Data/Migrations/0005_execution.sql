-- The copy the user wants to keep among identical files.
ALTER TABLE files ADD COLUMN is_preferred INTEGER NOT NULL DEFAULT 0 CHECK (is_preferred IN (0, 1));

-- Originals are put aside instead of deleted. Both tables were never used before this version, so they are empty.
DROP TABLE action_log;
DROP TABLE execute_sessions;

CREATE TABLE execute_sessions (
    id           INTEGER PRIMARY KEY,
    mode         TEXT    NOT NULL CHECK (mode IN ('copy', 'set_aside')),
    source_root  TEXT    NOT NULL,
    target_root  TEXT    NOT NULL,
    status       TEXT    NOT NULL DEFAULT 'running'
                 CHECK (status IN ('running', 'completed', 'cancelled', 'failed', 'undone', 'partially_undone')),
    total_files  INTEGER NOT NULL DEFAULT 0,
    started_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT
) STRICT;

-- A 'pending' entry is written BEFORE touching the disk, so after a crash we know what to check.
-- Undo walks a session from the highest id down. A session with entries cannot be deleted.
CREATE TABLE action_log (
    id           INTEGER PRIMARY KEY,
    session_id   INTEGER NOT NULL REFERENCES execute_sessions (id) ON DELETE RESTRICT,
    file_id      INTEGER REFERENCES files (id) ON DELETE SET NULL,
    action       TEXT    NOT NULL CHECK (action IN ('copy', 'set_aside')),
    status       TEXT    NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'done', 'failed', 'undone')),
    from_path    TEXT    NOT NULL,
    to_path      TEXT    NOT NULL,
    sha256       TEXT    NOT NULL,
    error        TEXT,
    created_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT
) STRICT;

CREATE INDEX ix_action_log_session ON action_log (session_id, id);
CREATE INDEX ix_action_log_file ON action_log (file_id);
