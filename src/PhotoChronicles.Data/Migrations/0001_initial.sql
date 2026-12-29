-- Conventions:
--   *_at         UTC time, ISO-8601 with "Z" (application events)
--   media dates  local time from the file, ISO-8601 without zone, BEFORE the device clock offset
--   paths        absolute, exactly as returned by the OS

CREATE TABLE scans (
    id            INTEGER PRIMARY KEY,
    root_path     TEXT    NOT NULL,
    status        TEXT    NOT NULL DEFAULT 'running'
                  CHECK (status IN ('running', 'completed', 'cancelled', 'failed')),
    total_files   INTEGER NOT NULL DEFAULT 0,
    scanned_files INTEGER NOT NULL DEFAULT 0,
    error_files   INTEGER NOT NULL DEFAULT 0,
    started_at    TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at  TEXT
) STRICT;

CREATE TABLE calendar_events (
    id         INTEGER PRIMARY KEY,
    start_date TEXT NOT NULL CHECK (start_date IS date(start_date)),
    end_date   TEXT NOT NULL CHECK (end_date IS date(end_date)),
    -- Times (HH:MM) are optional; NULL = all day.
    start_time TEXT CHECK (start_time IS NULL OR start_time IS strftime('%H:%M', start_time)),
    end_time   TEXT CHECK (end_time IS NULL OR end_time IS strftime('%H:%M', end_time)),
    title      TEXT,
    location   TEXT,
    latitude   REAL CHECK (latitude BETWEEN -90 AND 90),
    longitude  REAL CHECK (longitude BETWEEN -180 AND 180),
    note       TEXT,
    kind       TEXT NOT NULL DEFAULT 'approved' CHECK (kind IN ('approved', 'proposal')),
    source     TEXT NOT NULL DEFAULT 'manual' CHECK (source IN ('manual', 'gps', 'folder', 'import')),
    created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    updated_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    CHECK (end_date >= start_date),
    CHECK (start_date <> end_date OR start_time IS NULL OR end_time IS NULL OR end_time >= start_time),
    CHECK ((latitude IS NULL) = (longitude IS NULL))
) STRICT;

CREATE INDEX ix_calendar_events_dates ON calendar_events (start_date, end_date);

CREATE TABLE device_profiles (
    id                   INTEGER PRIMARY KEY,
    -- Empty make/model is allowed (e.g. WhatsApp strips EXIF).
    make                 TEXT    NOT NULL DEFAULT '' COLLATE NOCASE,
    model                TEXT    NOT NULL DEFAULT '' COLLATE NOCASE,
    -- GLOB file name pattern used when EXIF is missing, e.g. 'GX*.MP4'.
    filename_pattern     TEXT    NOT NULL DEFAULT '' COLLATE NOCASE,
    alias                TEXT    NOT NULL CHECK (alias <> ''),
    category             TEXT    NOT NULL
                         CHECK (category IN ('phone', 'camera', 'action_camera', 'drone', 'messenger')),
    clock_offset_seconds INTEGER NOT NULL DEFAULT 0,
    UNIQUE (make, model, filename_pattern),
    CHECK (make <> '' OR model <> '' OR filename_pattern <> '')
) STRICT;

-- Devices waiting for an alias. File counts are computed from files.
CREATE TABLE unknown_devices (
    id              INTEGER PRIMARY KEY,
    make            TEXT    NOT NULL DEFAULT '' COLLATE NOCASE,
    model           TEXT    NOT NULL DEFAULT '' COLLATE NOCASE,
    suggested_alias TEXT,
    is_ignored      INTEGER NOT NULL DEFAULT 0 CHECK (is_ignored IN (0, 1)),
    first_seen_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    UNIQUE (make, model)
) STRICT;

-- One row = one file at one path. Copies of the same photo are separate rows sharing the same sha256.
CREATE TABLE files (
    id                   INTEGER PRIMARY KEY,
    last_scan_id         INTEGER REFERENCES scans (id) ON DELETE SET NULL,
    path                 TEXT    NOT NULL,
    file_name            TEXT    NOT NULL,
    kind                 TEXT    NOT NULL CHECK (kind IN ('photo', 'video', 'companion')),
    -- A companion file (THM, LRV, SRT, AAC) points to its video.
    companion_of_id      INTEGER REFERENCES files (id) ON DELETE SET NULL,
    state                TEXT    NOT NULL DEFAULT 'present' CHECK (state IN ('present', 'missing', 'removed')),

    -- Size + last write time let a rescan skip hashing unchanged files.
    size_bytes           INTEGER NOT NULL CHECK (size_bytes >= 0),
    last_write_utc_ticks INTEGER NOT NULL,
    -- NULL = not computed yet. Intentionally not UNIQUE.
    sha256               TEXT CHECK (sha256 IS NULL OR (length(sha256) = 64 AND sha256 NOT GLOB '*[^0-9a-f]*')),

    -- The chosen date; every date found is kept in file_dates.
    date_best            TEXT,
    date_best_source     TEXT,
    date_is_manual       INTEGER NOT NULL DEFAULT 0 CHECK (date_is_manual IN (0, 1)),

    latitude             REAL CHECK (latitude BETWEEN -90 AND 90),
    longitude            REAL CHECK (longitude BETWEEN -180 AND 180),
    width                INTEGER,
    height               INTEGER,
    device_make          TEXT COLLATE NOCASE,
    device_model         TEXT COLLATE NOCASE,
    device_profile_id    INTEGER REFERENCES device_profiles (id) ON DELETE SET NULL,

    -- Plan (Dry-Run). target_path is computed by the app, target_path_override is entered by the user.
    calendar_event_id    INTEGER REFERENCES calendar_events (id) ON DELETE SET NULL,
    target_path          TEXT,
    target_path_override TEXT,
    plan_status          TEXT CHECK (plan_status IN
                             ('ok', 'multiple_locations', 'missing_date', 'duplicate', 'conflict')),
    is_included          INTEGER NOT NULL DEFAULT 1 CHECK (is_included IN (0, 1)),
    scan_error           TEXT,

    CHECK ((latitude IS NULL) = (longitude IS NULL)),
    CHECK ((date_best IS NULL) = (date_best_source IS NULL)),
    CHECK (companion_of_id IS NULL OR kind = 'companion')
) STRICT;

-- Unique only among present files: a formatted SD card gets DCIM/IMG_0001.jpg again.
CREATE UNIQUE INDEX ux_files_present_path ON files (path) WHERE state = 'present';
CREATE INDEX ix_files_sha256 ON files (sha256);
CREATE INDEX ix_files_date_best ON files (date_best);
CREATE INDEX ix_files_plan_status ON files (plan_status);
CREATE INDEX ix_files_device ON files (device_make, device_model);
CREATE INDEX ix_files_last_scan ON files (last_scan_id);
CREATE INDEX ix_files_device_profile ON files (device_profile_id);
CREATE INDEX ix_files_calendar_event ON files (calendar_event_id);
CREATE INDEX ix_files_companion_of ON files (companion_of_id) WHERE companion_of_id IS NOT NULL;

-- Every date found for a file. The earliest one wins by default.
CREATE TABLE file_dates (
    file_id  INTEGER NOT NULL REFERENCES files (id) ON DELETE CASCADE,
    source   TEXT    NOT NULL CHECK (source IN
                 ('exif_original', 'exif_digitized', 'exif_modified', 'video_created',
                  'file_name', 'folder_name', 'fs_created', 'fs_modified')),
    value    TEXT    NOT NULL,
    -- 0 = only the day is known (e.g. from the file name); the 00:00 time is meaningless.
    has_time INTEGER NOT NULL CHECK (has_time IN (0, 1)),
    PRIMARY KEY (file_id, source)
) STRICT, WITHOUT ROWID;

-- Key: coordinates * 1000, rounded (about 100 m). Integers make the comparison exact.
CREATE TABLE geocode_cache (
    latitude_e3  INTEGER NOT NULL,
    longitude_e3 INTEGER NOT NULL,
    place        TEXT,
    country_code TEXT,
    provider     TEXT    NOT NULL,
    fetched_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    PRIMARY KEY (latitude_e3, longitude_e3)
) STRICT, WITHOUT ROWID;

CREATE TABLE execute_sessions (
    id           INTEGER PRIMARY KEY,
    mode         TEXT    NOT NULL CHECK (mode IN ('copy', 'move')),
    target_root  TEXT    NOT NULL,
    status       TEXT    NOT NULL DEFAULT 'running'
                 CHECK (status IN ('running', 'completed', 'cancelled', 'failed', 'undone', 'partially_undone')),
    total_files  INTEGER NOT NULL DEFAULT 0,
    started_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT,
    undone_at    TEXT
) STRICT;

-- A 'pending' entry is written BEFORE touching the disk, so after a crash we know what to check.
-- Undo walks a session from the highest id down. A session with entries cannot be deleted.
CREATE TABLE action_log (
    id           INTEGER PRIMARY KEY,
    session_id   INTEGER NOT NULL REFERENCES execute_sessions (id) ON DELETE RESTRICT,
    file_id      INTEGER REFERENCES files (id) ON DELETE SET NULL,
    action       TEXT    NOT NULL CHECK (action IN ('create_folder', 'copy', 'delete_source')),
    status       TEXT    NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'done', 'failed', 'undone')),
    from_path    TEXT,
    to_path      TEXT,
    sha256       TEXT,
    size_bytes   INTEGER,
    error        TEXT,
    created_at   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%SZ', 'now')),
    completed_at TEXT,
    CHECK (action = 'create_folder' OR (from_path IS NOT NULL AND sha256 IS NOT NULL)),
    CHECK (action = 'delete_source' OR to_path IS NOT NULL)
) STRICT;

CREATE INDEX ix_action_log_session ON action_log (session_id, id);
CREATE INDEX ix_action_log_file ON action_log (file_id);
CREATE INDEX ix_action_log_sha256 ON action_log (sha256);
