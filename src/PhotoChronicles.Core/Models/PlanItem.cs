namespace PhotoChronicles.Core.Models;

/// <summary>Jeden plik w widoku Dry-Run.</summary>
public sealed record PlanItem(
    long Id,
    string FileName,
    string SourcePath,
    MediaKind Kind,
    long SizeBytes,
    string Hash,
    DateTimeOffset? Date,
    string DateSource,
    string DeviceAlias,
    string DeviceModel,
    string EventName,
    string TargetPath,
    PlanStatus Status,
    bool IncludedInPlan,
    GeoPoint? Location,
    TimeSpan ClockOffset);
