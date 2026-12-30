using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.Sample;

public sealed class SampleSettings : ISettingsRepository
{
    private TargetLayout _layout = TargetLayout.DeviceSubfolders;

    public Task<TargetLayout> GetLayoutAsync(CancellationToken cancellationToken = default) => Task.FromResult(_layout);

    public Task<string?> GetLanguageAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

    public Task SetLanguageAsync(string language, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetLayoutAsync(TargetLayout layout, CancellationToken cancellationToken = default)
    {
        _layout = layout;
        return Task.CompletedTask;
    }
}
