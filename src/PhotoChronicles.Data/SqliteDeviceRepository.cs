using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data;

public sealed class SqliteDeviceRepository(Database database) : SqliteRepository(database), IDeviceRepository
{
    public Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT d.make, d.model, d.alias, d.category, d.clock_offset_seconds, count(f.id) AS file_count
            FROM device_profiles d
            LEFT JOIN files f ON f.device_profile_id = d.id AND f.state = 'present'
            GROUP BY d.id
            ORDER BY d.alias COLLATE NOCASE
            """,
            reader => new DeviceProfile(
                reader.Text("make"),
                reader.Text("model"),
                reader.Text("alias"),
                EnumText.Category.ToValue(reader.Text("category")),
                TimeSpan.FromSeconds(reader.Integer("clock_offset_seconds")),
                (int)reader.Integer("file_count")),
            cancellationToken);

    public Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(
        CancellationToken cancellationToken = default) =>
        QueryAsync(
            """
            SELECT u.make, u.model, u.suggested_alias, count(f.id) AS file_count
            FROM unknown_devices u
            LEFT JOIN files f
                ON f.device_make = u.make AND f.device_model = u.model
                AND f.device_profile_id IS NULL AND f.state = 'present'
            WHERE u.is_ignored = 0
            GROUP BY u.id
            ORDER BY file_count DESC, u.id
            """,
            reader => new UnknownDevice(
                string.Join(" · ", new[] { reader.Text("make"), reader.Text("model") }.Where(part => part.Length > 0)),
                (int)reader.Integer("file_count"),
                reader.Text("suggested_alias")),
            cancellationToken);
}
