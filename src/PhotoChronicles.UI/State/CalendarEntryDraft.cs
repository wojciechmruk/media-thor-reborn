using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.State;

/// <summary>Editable copy of a calendar entry, bound to the form fields.</summary>
public sealed class CalendarEntryDraft(CalendarEntry original)
{
    public DateOnly FirstDay { get; set; } = original.FirstDay;

    public DateOnly LastDay { get; set; } = original.LastDay;

    public TimeOnly? StartTime { get; set; } = original.StartTime;

    public TimeOnly? EndTime { get; set; } = original.EndTime;

    public string? Title { get; set; } = original.Title;

    public string? Location { get; set; } = original.Location;

    public string? Note { get; set; } = original.Note;

    /// <summary>Saving an entry also approves it if it was only a proposal.</summary>
    public CalendarEntry ToEntry() => original with
    {
        FirstDay = FirstDay,
        LastDay = LastDay,
        StartTime = StartTime,
        EndTime = EndTime,
        Title = Title?.Trim() ?? string.Empty,
        Location = Location?.Trim() ?? string.Empty,
        Note = Note,
        Kind = CalendarEntryKind.Approved,
    };
}
