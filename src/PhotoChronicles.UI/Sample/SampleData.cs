using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Sample;

/// <summary>Demo mode: mockup data kept in memory, the real database is not touched.</summary>
public static class SampleData
{
    public const string EnvironmentVariable = "PHOTOCHRONICLES_DEMO";

    public static bool IsRequested => Environment.GetEnvironmentVariable(EnvironmentVariable) == "1";

    /// <summary>Call after AddPhotoChroniclesUi, because it replaces the empty workspace.</summary>
    public static IServiceCollection AddSampleData(this IServiceCollection services) =>
        services
            .AddSingleton<IPlanRepository, SamplePlanRepository>()
            .AddSingleton<ICalendarRepository, SampleCalendarRepository>()
            .AddSingleton<IDeviceRepository, SampleDeviceRepository>()
            .AddScoped(_ =>
            {
                var workspace = new WorkspaceState();
                workspace.SetSourcePath(@"D:\Import\Telefon_2026-12");
                workspace.SetTargetPath(@"E:\Rodzinne_Archiwum");
                return workspace;
            });
}
