using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Tests.Calendar;

public sealed class FolderEventFinderTests
{
    [Theory]
    [InlineData("2026-03-08-Portlaoise-bowling", "2026-03-08", "2026-03-08", "Portlaoise bowling")]
    [InlineData("2025-03-12-frankfurt-am-main", "2025-03-12", "2025-03-12", "Frankfurt am main")]
    [InlineData("2026-12-20_24_Święta", "2026-12-20", "2026-12-24", "Święta")]
    [InlineData("2026-12-30_2027-01-02_Malta", "2026-12-30", "2027-01-02", "Malta")]
    [InlineData("2025-07-28 X", "2025-07-28", "2025-07-28", "X")]
    public void Find_DatedFolder_BecomesProposal(string folder, string first, string last, string title)
    {
        var entry = Assert.Single(Find($"/archive/{folder}/phone/a.jpg", $"/archive/{folder}/b.jpg"));

        Assert.Equal((DateOnly.Parse(first), DateOnly.Parse(last), title), (entry.FirstDay, entry.LastDay, entry.Title));
        Assert.Equal(CalendarEntryKind.Proposal, entry.Kind);
    }

    [Theory]
    [InlineData("2025-07-28")]
    [InlineData("2025-10-03-02")]
    [InlineData("2025-13-40-Trip")]
    [InlineData("20251003-17-13-55")]
    [InlineData("Plywanie")]
    public void Find_OtherFolder_IsIgnored(string folder) => Assert.Empty(Find($"/archive/{folder}/a.jpg"));

    [Fact]
    public void Find_EventAlreadyInCalendar_IsNotRepeated()
    {
        var day = new DateOnly(2025, 7, 28);
        var existing = new CalendarEntry(5, day, day, null, null, "", "Siemiany", null, CalendarEntryKind.Approved, 0);

        Assert.Empty(FolderEventFinder.Find(["/archive/2025-07-28-siemiany/a.jpg"], [existing]));
    }

    private static IReadOnlyList<CalendarEntry> Find(params string[] paths) => FolderEventFinder.Find(paths, []);
}
