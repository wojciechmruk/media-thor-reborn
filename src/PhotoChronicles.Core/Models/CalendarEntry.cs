namespace PhotoChronicles.Core.Models;

/// <summary>A calendar entry: an approved event or a proposal derived from GPS. Id is 0 until the entry is saved.</summary>
public sealed record CalendarEntry(
    long Id,
    DateOnly FirstDay,
    DateOnly LastDay,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string Title,
    string Location,
    string? Note,
    CalendarEntryKind Kind,
    int FileCount);
