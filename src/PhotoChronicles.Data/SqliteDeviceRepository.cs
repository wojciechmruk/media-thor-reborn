using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data;

public sealed class SqliteDeviceRepository(Database database) : SqliteRepository(database), IDeviceRepository
{
    public Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT d.id, d.make, d.model, d.filename_pattern, d.alias, d.category, d.clock_offset_seconds,
                   count(f.id) AS file_count
            FROM device_profiles d
            LEFT JOIN files f ON f.device_profile_id = d.id AND f.state = 'present'
            GROUP BY d.id
            ORDER BY d.alias COLLATE NOCASE
            """,
            reader => new DeviceProfile(
                reader.Integer("id"),
                reader.Text("make"),
                reader.Text("model"),
                reader.Text("filename_pattern"),
                reader.Text("alias"),
                EnumText.Category.ToValue(reader.Text("category")),
                TimeSpan.FromSeconds(reader.Integer("clock_offset_seconds")),
                (int)reader.Integer("file_count")),
            cancellationToken);

    public Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT coalesce(f.device_make, '') AS make, coalesce(f.device_model, '') AS model, count(*) AS file_count
            FROM files f
            WHERE f.state = 'present' AND f.device_profile_id IS NULL
                AND (f.device_make IS NOT NULL OR f.device_model IS NOT NULL)
            GROUP BY coalesce(f.device_make, '') COLLATE NOCASE, coalesce(f.device_model, '') COLLATE NOCASE
            ORDER BY file_count DESC, make, model
            """,
            reader => new UnknownDevice(reader.Text("make"), reader.Text("model"), (int)reader.Integer("file_count")),
            cancellationToken);

    public Task SaveAsync(DeviceProfile device, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            device.Id == 0
                ? """
                  INSERT INTO device_profiles (make, model, filename_pattern, alias, category, clock_offset_seconds)
                  VALUES ($make, $model, $pattern, $alias, $category, $offset)
                  ON CONFLICT (make, model, filename_pattern) DO UPDATE SET
                      alias = excluded.alias, category = excluded.category,
                      clock_offset_seconds = excluded.clock_offset_seconds
                  """
                : """
                  UPDATE device_profiles
                  SET filename_pattern = $pattern, alias = $alias, category = $category, clock_offset_seconds = $offset
                  WHERE id = $id
                  """,
            cancellationToken,
            ("$id", device.Id),
            ("$make", device.Make),
            ("$model", device.Model),
            ("$pattern", device.FileNamePattern.Trim()),
            ("$alias", device.Alias.Trim()),
            ("$category", EnumText.Category.ToText(device.Category)),
            ("$offset", (long)device.ClockOffset.TotalSeconds));

    // GLOB is case-sensitive, unlike file names written by cameras. The longest pattern is the most specific one.
    public Task AssignFilesAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            """
            WITH matches AS (
                SELECT f.id AS file_id, CASE
                    WHEN f.device_make IS NOT NULL OR f.device_model IS NOT NULL THEN (
                        SELECT d.id FROM device_profiles d
                        WHERE d.make = coalesce(f.device_make, '') AND d.model = coalesce(f.device_model, '')
                        ORDER BY d.id LIMIT 1)
                    ELSE (
                        SELECT d.id FROM device_profiles d
                        WHERE d.filename_pattern <> '' AND upper(f.file_name) GLOB upper(d.filename_pattern)
                        ORDER BY length(d.filename_pattern) DESC, d.id LIMIT 1)
                    END AS profile_id
                FROM files f
                WHERE f.state = 'present' AND f.kind <> 'companion'
            )
            UPDATE files SET device_profile_id = matches.profile_id
            FROM matches
            WHERE files.id = matches.file_id AND files.device_profile_id IS NOT matches.profile_id
            """,
            cancellationToken);
}
