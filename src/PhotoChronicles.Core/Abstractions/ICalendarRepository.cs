using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public interface ICalendarRepository
{
    /// <summary>Returns entries that overlap the given range (both days inclusive).</summary>
    Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the entry when its Id is 0, otherwise updates it. Returns the entry id.</summary>
    Task<long> SaveAsync(CalendarEntry entry, CancellationToken cancellationToken = default);

    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}
