using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.MediaThorImport;

namespace PhotoChronicles.Data.Tests;

public sealed class MediaThorImportTests : DatabaseTest
{
    [Theory]
    [InlineData("London Zoo", "London", "", "Zoo", null)]
    [InlineData("London", "London", "Museum", "", "Museum")]
    [InlineData("Zolta Lodka", "Gdynia", "Żółta łódka", "Żółta łódka", null)]
    [InlineData("London Work", "London", "Work in London", "Work", "Work in London")]
    [InlineData("10500508 Garden", "", "10500508 Garden", "Garden", null)]
    [InlineData("Lodz Koncert", "Łódź", "", "Koncert", null)]
    [InlineData("10+Lat Firmy", "", "10+lat firmy", "10+lat firmy", null)]
    public void Convert_SingleDay_CleansName(string name, string location, string description, string title, string? note)
    {
        var entry = Assert.Single(CalendarConverter.Convert([Old(1, name, location, description)]));

        Assert.Equal((title, location, note), (entry.Title, entry.Location, entry.Note));
    }

    [Fact]
    public void Convert_NameThatIsOnlyADate_IsKeptOnlyWithAPlace()
    {
        var entry = Assert.Single(CalendarConverter.Convert(
            [Old(1, "2025-07-01", ""), Old(5, "2025-07-05", "London")]));

        Assert.Equal(("", "London"), (entry.Title, entry.Location));
    }

    [Fact]
    public void Convert_IdenticalDaysInARow_BecomeOneEvent()
    {
        var entries = CalendarConverter.Convert(
        [
            Old(1, "Paris", ""), Old(2, "Paris", "Paris", "Barbecue"), Old(2, "Work", ""), Old(3, "Paris", "Paris", "Forest"),
            Old(5, "Paris", "Paris"),
        ]);

        Assert.Equal(
            [(1, 3, ""), (2, 2, "Work"), (5, 5, "")],
            entries.Select(entry => (entry.FirstDay.Day, entry.LastDay.Day, entry.Title)));
        Assert.Equal(("Paris", "Barbecue; Forest"), (entries[0].Location, entries[0].Note));
    }

    [Fact]
    public async Task Save_Events_AreVisibleInCalendar()
    {
        var importer = new CalendarImporter(Database);
        Assert.False(await importer.HasImportedAsync());

        await importer.SaveAsync(CalendarConverter.Convert([Old(1, "Rome", "Rome"), Old(2, "Rome", "Rome")]));

        using var services = new ServiceCollection()
            .AddPhotoChroniclesData(Path.Combine(TempPath, "nested", "library.db")).BuildServiceProvider();
        var saved = Assert.Single(await services.GetRequiredService<ICalendarRepository>()
            .GetEntriesAsync(new DateOnly(2025, 7, 2), new DateOnly(2025, 7, 2)));
        Assert.Equal(("", "Rome", CalendarEntryKind.Approved), (saved.Title, saved.Location, saved.Kind));
        Assert.True(await importer.HasImportedAsync());
    }

    private static OldEvent Old(int day, string name, string location, string description = "") =>
        new(new DateOnly(2025, 7, day), new DateOnly(2025, 7, day), name, location, description);
}
