namespace PhotoChronicles.Core.Models;

/// <summary>A calendar entry: an approved event or a proposal derived from GPS.</summary>
public sealed record CalendarEntry(
    DateOnly FirstDay,
    DateOnly LastDay,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string Title,
    string Location,
    string? Note,
    CalendarEntryKind Kind,
    int FileCount);
