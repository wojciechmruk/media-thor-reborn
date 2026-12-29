using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Models;

/// <summary>A single file in the Dry-Run view.</summary>
public sealed record PlanItem(
    long Id,
    string FileName,
    string SourcePath,
    MediaKind Kind,
    long SizeBytes,
    string Hash,
    DateTimeOffset? Date,
    DateSource? DateSource,
    string DeviceAlias,
    string DeviceModel,
    string EventName,
    string TargetPath,
    PlanStatus Status,
    bool IncludedInPlan,
    GeoPoint? Location,
    TimeSpan ClockOffset,
    int? Width = null,
    int? Height = null);
