using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Sample;

/// <summary>Dane przykładowe kalendarza z makiety grudnia 2026.</summary>
public sealed class SampleCalendarRepository : ICalendarRepository
{
    private static readonly IReadOnlyList<CalendarEntry> Entries =
    [
        new(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 5), null, null,
            "Zawody BJJ", "Portlaoise", null,
            CalendarEntryKind.Approved, 64),

        new(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 12), null, null,
            "Dublin", "Dublin", null,
            CalendarEntryKind.Proposal, 17),

        new(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 24), null, null,
            "Święta i Wyjazd", "Portlaoise", null,
            CalendarEntryKind.Approved, 204),

        new(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27),
            new TimeOnly(8, 0), new TimeOnly(13, 30),
            "Valletta", "Malta", "Rano Valletta, po południu prom na Gozo.",
            CalendarEntryKind.Approved, 21),

        new(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27),
            new TimeOnly(13, 30), null,
            "Gozo", "Gozo", null,
            CalendarEntryKind.Approved, 17),

        new(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), null, null,
            "Mellieħa", "Mellieħa", null,
            CalendarEntryKind.Proposal, 14),
    ];

    public Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CalendarEntry>>(
            Entries.Where(entry => entry.LastDay >= from && entry.FirstDay <= to).ToList());
}
