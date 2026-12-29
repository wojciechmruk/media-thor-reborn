using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Thumbnails;

/// <param name="Hash">SHA-256 of the content, so identical files share one thumbnail.</param>
public sealed record ThumbnailRequest(string Path, string Hash, MediaKind Kind);
