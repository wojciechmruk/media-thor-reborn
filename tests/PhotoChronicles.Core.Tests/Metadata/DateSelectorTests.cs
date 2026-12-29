using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Tests.Metadata;

public sealed class DateSelectorTests
{
    private static readonly DateTime Now = new(2026, 1, 1);
    private static readonly DateTime Taken = new(2025, 7, 29, 0, 30, 0);

    [Fact]
    public void Select_FileDateOneHourEarlier_PrefersExif() =>
        AssertSelected(DateSource.ExifOriginal,
            new(DateSource.FileModified, Taken.AddHours(-1)), new(DateSource.ExifOriginal, Taken));

    [Fact]
    public void Select_DateYearsEarlier_WinsOverMoreReliableSource() =>
        AssertSelected(DateSource.FileName,
            new(DateSource.ExifOriginal, Taken), new(DateSource.FileName, Taken.AddYears(-6)));

    [Fact]
    public void Select_ExactlyOneDayApart_AreDifferentMoments() =>
        AssertSelected(DateSource.FileModified,
            new(DateSource.ExifOriginal, Taken), new(DateSource.FileModified, Taken.AddDays(-1)));

    [Fact]
    public void Select_EventFolderNamedAfterFirstDay_DoesNotMovePhotoBack() =>
        AssertSelected(DateSource.ExifOriginal,
            new(DateSource.FolderName, Taken.Date.AddDays(-5), HasTime: false), new(DateSource.ExifOriginal, Taken));

    [Fact]
    public void Select_NoDateInFile_UsesFolderName() =>
        AssertSelected(DateSource.FolderName,
            new(DateSource.FolderName, Taken.Date.AddYears(-1), HasTime: false), new(DateSource.FileModified, Taken));

    [Theory]
    [InlineData("1904-01-01")]
    [InlineData("1970-01-01T01:00:00")]
    [InlineData("1980-01-01T00:03:00")]
    [InlineData("1015-05-12")]
    [InlineData("2031-01-01")]
    public void Select_ImplausibleDate_IsIgnored(string text)
    {
        var wrong = new DateCandidate(DateSource.ExifOriginal, DateTime.Parse(text));

        Assert.Null(DateSelector.Select([wrong], Now));
        AssertSelected(DateSource.FileModified, wrong, new(DateSource.FileModified, Taken));
    }

    [Fact]
    public void Select_NoCandidates_ReturnsNull() => Assert.Null(DateSelector.Select([], Now));

    private static void AssertSelected(DateSource expected, params DateCandidate[] candidates) =>
        Assert.Equal(expected, DateSelector.Select(candidates, Now)?.Source);
}
