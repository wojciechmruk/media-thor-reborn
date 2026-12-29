-- Version of the metadata reader that filled in the row; NULL = not read yet.
-- Raising the version in the app makes the next scan read metadata again without hashing.
ALTER TABLE files ADD COLUMN metadata_version INTEGER;
