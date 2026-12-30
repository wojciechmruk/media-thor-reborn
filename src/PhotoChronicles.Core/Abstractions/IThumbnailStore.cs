using PhotoChronicles.Core.Thumbnails;

namespace PhotoChronicles.Core.Abstractions;

public interface IThumbnailStore
{
    /// <summary>Folder with the thumbnails; it can be deleted at any time. Null when nothing is stored on disk.</summary>
    string? Folder { get; }

    /// <summary>False when FFmpeg is missing, so videos show an icon.</summary>
    bool SupportsVideo { get; }

    /// <summary>Returns a JPEG, created on first use, or null when no thumbnail can be made.</summary>
    Task<byte[]?> GetAsync(ThumbnailRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes all thumbnails and returns their number.</summary>
    Task<int> ClearAsync(CancellationToken cancellationToken = default);
}
