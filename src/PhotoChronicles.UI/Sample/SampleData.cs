using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.UI.Sample;

/// <summary>Demo mode: mockup data kept in memory, the real database is not touched.</summary>
public static class SampleData
{
    public const string EnvironmentVariable = "PHOTOCHRONICLES_DEMO";

    public static bool IsRequested => Environment.GetEnvironmentVariable(EnvironmentVariable) == "1";

    public static IServiceCollection AddSampleData(this IServiceCollection services) =>
        services
            .AddSingleton<IPlanRepository, SamplePlanRepository>()
            .AddSingleton<ICalendarRepository, SampleCalendarRepository>()
            .AddSingleton<IDeviceRepository, SampleDeviceRepository>()
            .AddSingleton<ISettingsRepository, SampleSettings>()
            .AddSingleton<IFolderNameRepository, SampleFolderNames>()
            .AddSingleton<IPlaceRepository, SamplePlaces>()
            .AddSingleton<IPlaceFinder, SamplePlaces>()
            .AddSingleton<IExecutor, SampleExecution>()
            .AddSingleton<IExecutionRepository, SampleExecution>()
            .AddSingleton<SampleLibrary>()
            .AddSingleton<IFolderScanner>(provider => provider.GetRequiredService<SampleLibrary>())
            .AddSingleton<IPlanner>(provider => provider.GetRequiredService<SampleLibrary>())
            .AddSingleton<IThumbnailStore>(provider => provider.GetRequiredService<SampleLibrary>())
            .AddSingleton<IFolderChecker, SampleFolders>()
            .AddSingleton<IRecentFolderRepository, SampleFolders>();
}
