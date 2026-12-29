using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Data;

public sealed class SqliteSettingsRepository(Database database) : SqliteRepository(database), ISettingsRepository
{
    private const string LayoutKey = "target_layout";

    public async Task<TargetLayout> GetLayoutAsync(CancellationToken cancellationToken = default) =>
        await ExecuteAsync("SELECT value FROM settings WHERE key = $key", cancellationToken, ("$key", LayoutKey)) is string text
            ? EnumText.Layout.ToValue(text)
            : TargetLayout.DeviceSubfolders;

    public Task SetLayoutAsync(TargetLayout layout, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            "INSERT INTO settings (key, value) VALUES ($key, $value) ON CONFLICT (key) DO UPDATE SET value = excluded.value",
            cancellationToken,
            ("$key", LayoutKey),
            ("$value", EnumText.Layout.ToText(layout)));
}
