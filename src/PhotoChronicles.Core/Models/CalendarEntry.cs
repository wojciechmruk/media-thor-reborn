namespace PhotoChronicles.Core.Models;

/// <summary>Wpis kalendarza: zatwierdzone wydarzenie albo propozycja z GPS.</summary>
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
