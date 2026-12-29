using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>Registers SQLite repositories. The database is created or upgraded on first use.</summary>
    public static IServiceCollection AddPhotoChroniclesData(this IServiceCollection services, string databasePath) =>
        services
            .AddSingleton(_ =>
            {
                var database = new Database(databasePath);
                database.Initialize();
                return database;
            })
            .AddSingleton<ICalendarRepository, SqliteCalendarRepository>()
            .AddSingleton<IDeviceRepository, SqliteDeviceRepository>()
            .AddSingleton<IPlanRepository, SqlitePlanRepository>()
            .AddSingleton<IRecentFolderRepository, SqliteRecentFolderRepository>()
            .AddSingleton<ISettingsRepository, SqliteSettingsRepository>()
            .AddSingleton<IFolderNameRepository, SqliteFolderNameRepository>()
            .AddSingleton<IPlaceRepository, SqlitePlaceRepository>()
            .AddSingleton<IExecutionRepository, SqliteExecutionRepository>()
            .AddSingleton<IScanRepository, SqliteScanRepository>();
}
