using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Abstractions;

public interface ISettingsRepository
{
    Task<TargetLayout> GetLayoutAsync(CancellationToken cancellationToken = default);

    Task SetLayoutAsync(TargetLayout layout, CancellationToken cancellationToken = default);

    /// <summary>Returns the language code, or null when the user has not chosen any.</summary>
    Task<string?> GetLanguageAsync(CancellationToken cancellationToken = default);

    Task SetLanguageAsync(string language, CancellationToken cancellationToken = default);
}
