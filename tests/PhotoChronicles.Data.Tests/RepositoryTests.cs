using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data.Tests;

public sealed class RepositoryTests : DatabaseTest
{
    private static readonly DateOnly Dec1 = new(2026, 12, 1);
    private static readonly DateOnly Dec31 = new(2026, 12, 31);

    private readonly SqliteCalendarRepository _calendar;

    public RepositoryTests() => _calendar = new SqliteCalendarRepository(Database);

    [Fact]
    public async Task Calendar_SaveNewEntry_ReadsBackTheSameValues()
    {
        var entry = Malta() with { StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(13, 30), Note = "Prom" };

        var id = await _calendar.SaveAsync(entry);

        Assert.Equal(entry with { Id = id }, Assert.Single(await _calendar.GetEntriesAsync(Dec1, Dec31)));
    }

    [Fact]
    public async Task Calendar_SaveExistingEntry_UpdatesItAndKeepsGps()
    {
        var id = await _calendar.SaveAsync(Malta());
        Execute("UPDATE calendar_events SET latitude = 35.9, longitude = 14.5");

        await _calendar.SaveAsync(Malta() with { Id = id, Title = "Ferie" });

        Assert.Equal("Ferie", Assert.Single(await _calendar.GetEntriesAsync(Dec1, Dec31)).Title);
        Assert.Equal(35.9, Scalar("SELECT latitude FROM calendar_events"));
    }

    [Fact]
    public async Task Calendar_SaveDeletedEntry_Throws() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => _calendar.SaveAsync(Malta() with { Id = 99 }));

    [Fact]
    public async Task Calendar_Delete_RemovesEntry()
    {
        await _calendar.DeleteAsync(await _calendar.SaveAsync(Malta()));

        Assert.Empty(await _calendar.GetEntriesAsync(Dec1, Dec31));
    }

    [Theory]
    [InlineData(29, 31, 1)]
    [InlineData(27, 27, 1)]
    [InlineData(1, 26, 0)]
    public async Task Calendar_GetEntries_ReturnsOverlappingOnly(int fromDay, int toDay, int expected)
    {
        await _calendar.SaveAsync(Malta());

        var entries = await _calendar.GetEntriesAsync(new DateOnly(2026, 12, fromDay), new DateOnly(2026, 12, toDay));

        Assert.Equal(expected, entries.Count);
    }

    [Fact]
    public async Task Plan_AppliesClockOffsetAndJoinsEventAndDevice()
    {
        var eventId = await _calendar.SaveAsync(Malta());
        Execute($"""
            INSERT INTO device_profiles (id, make, model, alias, category, clock_offset_seconds)
            VALUES (1, 'NIKON', 'D5100', 'Nikon_Stary', 'camera', 3600);
            INSERT INTO files (path, file_name, kind, size_bytes, last_write_utc_ticks, date_best, date_best_source,
                               device_model, device_profile_id, calendar_event_id, plan_status)
            VALUES ('/a.jpg', 'a.jpg', 'photo', 5, 1, '2026-12-27T15:40:00', 'exif_original', 'D5100', 1, {eventId}, 'ok'),
                   ('/a.thm', 'a.thm', 'companion', 5, 1, NULL, NULL, NULL, NULL, NULL, 'ok');
            """);

        var item = Assert.Single(await new SqlitePlanRepository(Database).GetPlanAsync("/"));

        Assert.Equal(new DateTimeOffset(2026, 12, 27, 16, 40, 0, TimeSpan.Zero), item.Date);
        Assert.Equal("Malta · Wakacje", item.EventName);
        Assert.Equal("Nikon_Stary", item.DeviceAlias);
        Assert.Equal(1, Assert.Single(await _calendar.GetEntriesAsync(Dec1, Dec31)).FileCount);
    }

    [Fact]
    public async Task Devices_CountFilesOfKnownAndUnknownDevices()
    {
        Execute("""
            INSERT INTO device_profiles (id, make, model, alias, category) VALUES (1, 'GoPro', 'HERO11', 'GoPro', 'action_camera');
            INSERT INTO unknown_devices (make, model) VALUES ('Apple', 'iPhone 15');
            INSERT INTO files (path, file_name, kind, size_bytes, last_write_utc_ticks, device_make, device_model, device_profile_id)
            VALUES ('/a.mp4', 'a.mp4', 'video', 1, 1, 'GoPro', 'HERO11', 1),
                   ('/b.jpg', 'b.jpg', 'photo', 1, 1, 'apple', 'IPHONE 15', NULL);
            """);
        var devices = new SqliteDeviceRepository(Database);

        var known = Assert.Single(await devices.GetDevicesAsync());
        var unknown = Assert.Single(await devices.GetUnknownDevicesAsync());

        Assert.Equal((DeviceCategory.ActionCamera, 1), (known.Category, known.FileCount));
        Assert.Equal(("Apple · iPhone 15", 1), (unknown.RawName, unknown.FileCount));
    }

    private static CalendarEntry Malta() => new(
        0, new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 30), null, null, "Wakacje", "Malta", null,
        CalendarEntryKind.Approved, 0);
}
