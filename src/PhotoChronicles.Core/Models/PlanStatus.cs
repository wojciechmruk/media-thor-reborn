namespace PhotoChronicles.Core.Models;

/// <summary>Status of a file in the plan.</summary>
public enum PlanStatus
{
    Ok,
    MultipleLocationsInDay,
    MissingDate,
    Duplicate,
    Conflict,
}
