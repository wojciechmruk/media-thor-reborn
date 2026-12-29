namespace PhotoChronicles.Core.Models;

/// <summary>Status pliku w planie Dry-Run.</summary>
public enum PlanStatus
{
    Ok,
    MultipleLocationsInDay,
    MissingDate,
    Duplicate,
    Conflict,
}
