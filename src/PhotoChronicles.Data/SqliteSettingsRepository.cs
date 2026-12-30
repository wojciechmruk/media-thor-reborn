using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Data;

public sealed class SqliteSettingsRepository(Database database) : SqliteRepository(database), ISettingsRepository
{
    private const string LayoutKey = "target_layout";
    private const string LanguageKey = "language";

    public async Task<TargetLayout> GetLayoutAsync(CancellationToken cancellationToken = default) =>
        await GetAsync(LayoutKey, cancellationToken) is { } text ? EnumText.Layout.ToValue(text) : TargetLayout.DeviceSubfolders;

    public Task SetLayoutAsync(TargetLayout layout, CancellationToken cancellationToken = default) =>
        SetAsync(LayoutKey, EnumText.Layout.ToText(layout), cancellationToken);

    public Task<string?> GetLanguageAsync(CancellationToken cancellationToken = default) =>
        GetAsync(LanguageKey, cancellationToken);

    public Task SetLanguageAsync(string language, CancellationToken cancellationToken = default) =>
        SetAsync(LanguageKey, language, cancellationToken);

    private async Task<string?> GetAsync(string key, CancellationToken cancellationToken) =>
        await ExecuteAsync("SELECT value FROM settings WHERE key = $key", cancellationToken, ("$key", key)) as string;

    private Task SetAsync(string key, string value, CancellationToken cancellationToken) =>
        ExecuteAsync(
            "INSERT INTO settings (key, value) VALUES ($key, $value) ON CONFLICT (key) DO UPDATE SET value = excluded.value",
            cancellationToken,
            ("$key", key),
            ("$value", value));
}
