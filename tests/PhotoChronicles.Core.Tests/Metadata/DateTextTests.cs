using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Tests.Metadata;

public sealed class DateTextTests
{
    [Theory]
    [InlineData("IMG_20250728_091643", "2025-07-28T09:16:43", true)]
    [InlineData("IMG_20250728_091643 (copy)", "2025-07-28T09:16:43", true)]
    [InlineData("Screenshot_20250730-091500", "2025-07-30T09:15:00", true)]
    [InlineData("Screenshot 2025-07-30 at 09.15.00", "2025-07-30T09:15:00", true)]
    [InlineData("MVIMG_20250728_091643123", "2025-07-28T09:16:43", true)]
    [InlineData("20250728091643", null, false)]
    [InlineData("IMG-20250728-WA0003", "2025-07-28", false)]
    [InlineData("2025_07_28 dinner", "2025-07-28", false)]
    [InlineData("IMG_20250728_996143", "2025-07-28", false)]
    [InlineData("IMG_20251345_20250728", "2025-07-28", false)]
    [InlineData("received_10150512345", null, false)]
    [InlineData("FB_IMG_1753700000000", null, false)]
    [InlineData("DSC_0001", null, false)]
    public void Find_Name_ReturnsDate(string name, string? expected, bool hasTime)
    {
        (DateTime, bool)? value = expected is null ? null : (DateTime.Parse(expected), hasTime);

        Assert.Equal(value, DateText.Find(name));
    }
}
