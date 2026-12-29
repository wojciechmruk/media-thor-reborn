using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI;

public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// Rejestruje UI wspólne dla wszystkich hostów (Photino, podgląd w przeglądarce).
    /// Repozytoria są przykładowe; kolejne kroki podmieniają je na implementacje z bazy.
    /// </summary>
    public static IServiceCollection AddPhotoChroniclesUi(this IServiceCollection services) =>
        services
            .AddSingleton<IPlanRepository, SamplePlanRepository>()
            .AddSingleton<ICalendarRepository, SampleCalendarRepository>()
            .AddSingleton<IDeviceRepository, SampleDeviceRepository>()
            .AddSingleton<PlanState>()
            .AddSingleton<WorkspaceState>();
}
