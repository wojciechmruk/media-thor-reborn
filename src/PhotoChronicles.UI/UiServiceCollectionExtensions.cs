using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI;

public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the UI shared by all hosts (Photino, browser preview).
    /// Repositories hold sample data; later steps replace them with database implementations.
    /// </summary>
    public static IServiceCollection AddPhotoChroniclesUi(this IServiceCollection services) =>
        services
            .AddLogging()
            .AddLocalization()
            .AddSingleton<IPlanRepository, SamplePlanRepository>()
            .AddSingleton<ICalendarRepository, SampleCalendarRepository>()
            .AddSingleton<IDeviceRepository, SampleDeviceRepository>()
            .AddSingleton<PlanState>()
            .AddSingleton<WorkspaceState>();
}
