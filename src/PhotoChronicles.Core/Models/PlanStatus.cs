namespace PhotoChronicles.Core.Models;

/// <summary>Status of a file in the Dry-Run plan.</summary>
public enum PlanStatus
{
    Ok,
    MultipleLocationsInDay,
    MissingDate,
    Duplicate,
    Conflict,
}
