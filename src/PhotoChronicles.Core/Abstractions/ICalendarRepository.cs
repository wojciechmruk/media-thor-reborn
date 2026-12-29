using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public interface ICalendarRepository
{
    Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}
