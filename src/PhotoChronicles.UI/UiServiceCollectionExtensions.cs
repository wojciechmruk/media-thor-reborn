using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI;

public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the UI shared by all hosts (Photino, browser preview). The host adds the repositories.
    /// View state is scoped, so every window or browser tab has its own.
    /// </summary>
    public static IServiceCollection AddPhotoChroniclesUi(this IServiceCollection services) =>
        services
            .AddLogging()
            .AddLocalization()
            .AddScoped<PlanState>()
            .AddScoped<WorkspaceState>();
}
