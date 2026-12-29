using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Hashing;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Metadata.Sources;
using PhotoChronicles.Core.Places;
using PhotoChronicles.Core.Planning;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core;

public static class CoreServiceCollectionExtensions
{
    /// <summary>Registers folder checks, scanning, metadata reading, planning and execution. Repositories come from the data project
    /// and names of places from the geocoding project.</summary>
    public static IServiceCollection AddPhotoChroniclesCore(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IDateSource, ExifDateSource>()
            .AddSingleton<IDateSource, VideoDateSource>()
            .AddSingleton<IDateSource, FileNameDateSource>()
            .AddSingleton<IDateSource, FolderNameDateSource>()
            .AddSingleton<IDateSource, FileSystemDateSource>()
            .AddSingleton<IMetadataReader, MetadataReader>()
            .AddSingleton<IFolderChecker, FolderChecker>()
            .AddSingleton<IFileDiscovery, FileDiscovery>()
            .AddSingleton<IFileHasher, Sha256FileHasher>()
            .AddSingleton<IFolderScanner, FolderScanner>()
            .AddSingleton<IPlanner, Planner>()
            .AddSingleton<IPlaceFinder, PlaceFinder>()
            .AddSingleton<IFileTransfer, FileTransfer>()
            .AddSingleton<IExecutor, Executor>();
}
