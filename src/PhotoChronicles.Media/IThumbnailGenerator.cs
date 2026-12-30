using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Media;

/// <summary>Makes thumbnails of one kind of media.</summary>
public interface IThumbnailGenerator
{
    MediaKind Kind { get; }

    /// <summary>False when a required tool is missing.</summary>
    bool IsAvailable { get; }

    /// <summary>Writes a JPEG that fits in a size x size square. Returns false when the file cannot be shown.</summary>
    Task<bool> TryCreateAsync(string sourcePath, string targetPath, int size, CancellationToken cancellationToken);
}
