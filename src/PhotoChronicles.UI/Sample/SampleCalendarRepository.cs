using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Sample;

/// <summary>Sample calendar from the December 2026 mockup.</summary>
public sealed class SampleCalendarRepository : ICalendarRepository
{
    private IReadOnlyList<CalendarEntry> _entries =
    [
        new(1, new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 5), null, null,
            "Zawody BJJ", "Portlaoise", null,
            CalendarEntryKind.Approved, 64),

        new(2, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 12), null, null,
            "Dublin", "Dublin", null,
            CalendarEntryKind.Proposal, 17),

        new(3, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 24), null, null,
            "Święta i Wyjazd", "Portlaoise", null,
            CalendarEntryKind.Approved, 204),

        new(4, new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27),
            new TimeOnly(8, 0), new TimeOnly(13, 30),
            "Valletta", "Malta", "Rano Valletta, po południu prom na Gozo.",
            CalendarEntryKind.Approved, 21),

        new(5, new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27),
            new TimeOnly(13, 30), null,
            "Gozo", "Gozo", null,
            CalendarEntryKind.Approved, 17),

        new(6, new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), null, null,
            "Mellieħa", "Mellieħa", null,
            CalendarEntryKind.Proposal, 14),
    ];

    public Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CalendarEntry>>(
            _entries.Where(entry => entry.LastDay >= from && entry.FirstDay <= to).ToList());

    public Task<long> SaveAsync(CalendarEntry entry, CancellationToken cancellationToken = default)
    {
        var id = entry.Id != 0 ? entry.Id : _entries.Select(existing => existing.Id).DefaultIfEmpty().Max() + 1;
        _entries = [.. _entries.Where(existing => existing.Id != id), entry with { Id = id }];
        return Task.FromResult(id);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        _entries = _entries.Where(entry => entry.Id != id).ToList();
        return Task.CompletedTask;
    }
}
