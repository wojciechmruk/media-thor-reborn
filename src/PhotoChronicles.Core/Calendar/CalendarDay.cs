using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>An event visible on a given day. A continuation is any day other than the first day of the entry.</summary>
public sealed record CalendarDayEvent(CalendarEntry Entry, bool IsContinuation);

/// <summary>A single cell of the month grid.</summary>
public sealed record CalendarDay(DateOnly Date, bool IsInMonth, IReadOnlyList<CalendarDayEvent> Events);
