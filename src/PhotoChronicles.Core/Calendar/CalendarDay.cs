using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>Wydarzenie widoczne w danym dniu. Kontynuacja to dzień inny niż pierwszy dzień wpisu.</summary>
public sealed record CalendarDayEvent(CalendarEntry Entry, bool IsContinuation);

/// <summary>Jedna komórka siatki miesiąca.</summary>
public sealed record CalendarDay(DateOnly Date, bool IsInMonth, IReadOnlyList<CalendarDayEvent> Events);
