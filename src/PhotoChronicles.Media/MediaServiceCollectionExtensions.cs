using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Media;

public static class MediaServiceCollectionExtensions
{
    /// <summary>Registers thumbnails kept in the given folder.</summary>
    public static IServiceCollection AddPhotoChroniclesMedia(this IServiceCollection services, string thumbnailFolder) =>
        services
            .AddSingleton<IThumbnailGenerator, PhotoThumbnailGenerator>()
            .AddSingleton<IThumbnailGenerator, VideoThumbnailGenerator>()
            .AddSingleton<IThumbnailStore>(provider =>
                new ThumbnailStore(thumbnailFolder, provider.GetServices<IThumbnailGenerator>()));
}
