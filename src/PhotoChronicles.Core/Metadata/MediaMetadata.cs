using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Metadata;

public enum DateSource
{
    ExifOriginal,
    ExifDigitized,
    ExifModified,
    VideoCreated,
    FileName,
    FolderName,
    FileCreated,
    FileModified,

    /// <summary>Entered by the user; never found by a reader.</summary>
    Manual,
}

/// <summary>A date found for a file, in local time without a zone.</summary>
/// <param name="HasTime">False when only the day is known; the 00:00 time is then meaningless.</param>
public sealed record DateCandidate(DateSource Source, DateTime Value, bool HasTime = true);

/// <summary>Everything read about a file. BestDate is one of Dates, or null when none is plausible.</summary>
public sealed record MediaMetadata(
    IReadOnlyList<DateCandidate> Dates,
    DateCandidate? BestDate,
    GeoPoint? Position = null,
    int? Width = null,
    int? Height = null,
    string? Make = null,
    string? Model = null);
