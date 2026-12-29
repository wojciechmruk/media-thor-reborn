-- Folders chosen in the top bar; the highest id is the most recent one.
CREATE TABLE recent_folders (
    id   INTEGER PRIMARY KEY,
    role TEXT NOT NULL CHECK (role IN ('source', 'target')),
    path TEXT NOT NULL,
    UNIQUE (role, path)
) STRICT;
