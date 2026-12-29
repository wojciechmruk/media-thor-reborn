using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Tests.Calendar;

public sealed class CalendarEntryTests
{
    [Theory]
    [InlineData("2026-12-05", "2026-12-05", "Portlaoise", "Zawody BJJ", "2026/12/2026-12-05_Portlaoise_Zawody_BJJ/")]
    [InlineData("2026-12-20", "2026-12-24", "", "Święta i Wyjazd", "2026/12/2026-12-20_24_Swieta_i_Wyjazd/")]
    [InlineData("2026-12-28", "2027-01-03", "Łódź", "", "2026/12/2026-12-28_2027-01-03_Lodz/")]
    [InlineData("2026-12-12", "2026-12-12", "Dublin", "dublin", "2026/12/2026-12-12_Dublin/")]
    [InlineData("2026-12-12", "2026-12-12", "../a", "b: c?", "2026/12/2026-12-12_a_b_c/")]
    [InlineData("2026-12-12", "2026-12-12", "???", "", "2026/12/2026-12-12/")]
    public void Folder_BuildsSafeName(string first, string last, string location, string title, string expected) =>
        Assert.Equal(expected, EventNaming.Folder(Entry(first, last, location, title)));

    [Fact]
    public void Validate_WithoutTitleAndLocation_ReportsMissingName() =>
        Assert.Equal(
            CalendarEntryProblem.MissingName,
            CalendarEntryRules.Validate(Entry("2026-12-05", "2026-12-05", " ", "")));

    [Theory]
    [InlineData("2026-12-05", "2026-12-04", null, null, CalendarEntryProblem.EndBeforeStart)]
    [InlineData("2026-12-05", "2026-12-05", 14, 8, CalendarEntryProblem.EndBeforeStart)]
    [InlineData("2026-12-05", "2026-12-06", 14, 8, null)]
    [InlineData("2026-12-05", "2026-12-05", 14, null, null)]
    public void Validate_ChecksRange(string first, string last, int? start, int? end, CalendarEntryProblem? expected)
    {
        var entry = Entry(first, last, "Malta", "") with
        {
            StartTime = start is { } from ? new TimeOnly(from, 0) : null,
            EndTime = end is { } to ? new TimeOnly(to, 0) : null,
        };

        Assert.Equal(expected, CalendarEntryRules.Validate(entry));
    }

    private static CalendarEntry Entry(string first, string last, string location, string title) =>
        new(0, DateOnly.Parse(first), DateOnly.Parse(last), null, null, title, location, null,
            CalendarEntryKind.Approved, 0);
}
