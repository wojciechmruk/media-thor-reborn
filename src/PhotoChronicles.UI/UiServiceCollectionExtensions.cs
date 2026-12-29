using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.UI.Folders;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI;

public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the UI shared by all hosts (Photino, browser preview). The host adds the repositories
    /// and may register its own folder dialog afterwards.
    /// View state is scoped, so every window or browser tab has its own.
    /// </summary>
    public static IServiceCollection AddPhotoChroniclesUi(this IServiceCollection services) =>
        services
            .AddLogging()
            .AddLocalization()
            .AddSingleton(TimeProvider.System)
            .AddSingleton<OperationGate>()
            .AddSingleton<IFolderBrowser, FolderBrowser>()
            .AddSingleton<IFolderPicker, NoFolderPicker>()
            .AddScoped<PlanState>()
            .AddScoped<WorkspaceState>()
            .AddScoped<LibraryState>()
            .AddScoped<PlaceState>()
            .AddScoped<ExecutionState>();
}
