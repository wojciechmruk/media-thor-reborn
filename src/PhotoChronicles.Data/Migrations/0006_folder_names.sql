-- Event names entered by the user for source folders. An empty name means: use no name.
CREATE TABLE folder_names (
    folder TEXT PRIMARY KEY,
    name   TEXT NOT NULL
) STRICT;

-- Name taken from the source folder, when the plan uses it instead of a calendar event.
ALTER TABLE files ADD COLUMN folder_label TEXT;
