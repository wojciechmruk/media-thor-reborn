using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Tests.Planning;

public sealed class PlanBuilderTests
{
    private static readonly DateTime Day = new(2025, 7, 28, 23, 30, 0);

    [Fact]
    public void Build_FileWithDate_GoesToDayFolder() =>
        Assert.Equal([new(1, "2025/07/2025-07-28/a.jpg", PlanStatus.Ok)], Build(File(1, "a.jpg", Day)));

    [Fact]
    public void Build_FileWithoutDate_GoesToReviewFolder() =>
        Assert.Equal([new(1, "_Do_Weryfikacji/a.jpg", PlanStatus.MissingDate)], Build(File(1, "a.jpg", null)));

    [Fact]
    public void Build_SameNames_GetSuffixesEvenWhenOnlyCaseDiffers() =>
        Assert.Equal(
            [
                new(1, "2025/07/2025-07-28/a.jpg", PlanStatus.Ok),
                new(2, "2025/07/2025-07-28/A_2.JPG", PlanStatus.Conflict),
                new(3, "2025/07/2025-07-28/a_3.jpg", PlanStatus.Conflict),
            ],
            Build(File(1, "a.jpg", Day), File(2, "A.JPG", Day), File(3, "a.jpg", Day)));

    [Fact]
    public void Build_NameTakenOnDisk_GetsSuffix() =>
        Assert.Equal(
            [new(1, "2025/07/2025-07-28/a_2.jpg", PlanStatus.Conflict)],
            PlanBuilder.Build(
                [File(1, "a.jpg", Day)],
                Rules with { ExistsInTarget = path => path == "2025/07/2025-07-28/a.jpg" }));

    [Fact]
    public void Build_Companions_FollowTheirVideoAndShareItsSuffix() =>
        Assert.Equal(
            [
                new(1, "2025/07/2025-07-28/DJI_1.SRT", PlanStatus.Ok),
                new(2, "2025/07/2025-07-28/DJI_1.MP4", PlanStatus.Ok),
                new(3, "2025/07/2025-07-28/DJI_1_2.SRT", PlanStatus.Conflict),
                new(4, "2025/07/2025-07-28/DJI_1_2.MP4", PlanStatus.Conflict),
            ],
            Build(
                File(1, "DJI_1.SRT", null, 2), File(2, "DJI_1.MP4", Day),
                File(3, "DJI_1.SRT", null, 4), File(4, "DJI_1.MP4", Day)));

    [Fact]
    public void Build_CompanionOfUnknownVideo_IsPlannedAlone() =>
        Assert.Equal(
            [new(1, "_Do_Weryfikacji/a.thm", PlanStatus.MissingDate)], Build(File(1, "a.thm", null, 99)));

    [Fact]
    public void Build_IdenticalFiles_KeepsTheShortestNameAndSkipsTheRest() =>
        Assert.Equal(
            [
                new(1, null, PlanStatus.Duplicate),
                new(2, "2025/07/2025-07-28/a.jpg", PlanStatus.Ok),
                new(3, null, PlanStatus.Duplicate),
            ],
            Build(
                File(1, "a (copy).jpg", Day) with { Sha256 = "x" },
                File(2, "a.jpg", Day) with { Sha256 = "x" },
                File(3, "a.jpg", Day) with { Sha256 = "x" }));

    [Fact]
    public void Build_FileAlreadyInArchive_IsDuplicate() =>
        Assert.Equal(
            [new(1, null, PlanStatus.Duplicate)],
            PlanBuilder.Build(
                [File(1, "a.jpg", Day) with { Sha256 = "x" }],
                Rules with { ArchivedHashes = new HashSet<string> { "x" } }));

    [Fact]
    public void Build_CompanionsOfDuplicate_AreSkippedToo()
    {
        var plan = Build(
            File(1, "v.mp4", Day) with { Sha256 = "x" }, File(2, "v (copy).mp4", Day) with { Sha256 = "x" },
            File(3, "v (copy).thm", null, 2));

        Assert.Equal([PlanStatus.Ok, PlanStatus.Duplicate, PlanStatus.Duplicate], plan.Select(item => item.Status));
    }

    [Fact]
    public void Build_FileDuringEvent_GoesToEventFolder() =>
        Assert.Equal(
            [new(1, "2025/07/2025-07-27_29_Siemiany/a.jpg", PlanStatus.Ok, 7)],
            PlanBuilder.Build([File(1, "a.jpg", Day)], Rules with { Events = [Event(7, "Siemiany")] }));

    [Fact]
    public void Build_TwoEquallyGoodEvents_AreMarkedForReview() =>
        Assert.Equal(
            PlanStatus.MultipleLocationsInDay,
            PlanBuilder.Build(
                [File(1, "a.jpg", Day)], Rules with { Events = [Event(7, "Siemiany"), Event(8, "Tynwald")] })[0].Status);

    [Fact]
    public void Build_KnownDevice_GetsSubfolder() =>
        Assert.Equal(
            "2025/07/2025-07-28/Zolty_GoPro/a.mp4",
            Build(File(1, "a.mp4", Day) with { DeviceAlias = "Żółty GoPro" })[0].TargetPath);

    [Fact]
    public void Build_SingleFolder_NamesFilesByTimeAndDevice() =>
        Assert.Equal(
            [
                "2025/07/2025-07-28/2025-07-28_233000_GoPro.mp4",
                "2025/07/2025-07-28/2025-07-28_233000_GoPro.thm",
                "2025/07/2025-07-28/2025-07-28_233000_GoPro.jpg",
                "2025/07/2025-07-28/2025-07-28_233000_GoPro_2.jpg",
            ],
            PlanBuilder.Build(
                [
                    File(1, "a.mp4", Day) with { DeviceAlias = "GoPro" }, File(2, "a.thm", null, 1),
                    File(3, "c.jpg", Day) with { DeviceAlias = "GoPro" }, File(4, "b.jpg", Day) with { DeviceAlias = "GoPro" },
                ],
                Rules with { Layout = TargetLayout.SingleFolder }).Select(item => item.TargetPath));

    private static readonly PlanRules Rules = new([], TargetLayout.DeviceSubfolders, new HashSet<string>(), _ => false);

    private static IReadOnlyList<PlanDecision> Build(params PlanInput[] files) => PlanBuilder.Build(files, Rules);

    // Every file has its own content unless a test says otherwise.
    private static PlanInput File(long id, string name, DateTime? date, long? companionOf = null) =>
        new(id, name, date, $"hash-{id}", CompanionOfId: companionOf);

    private static CalendarEntry Event(long id, string title) => new(
        id, new DateOnly(2025, 7, 27), new DateOnly(2025, 7, 29), null, null, title, "", null,
        CalendarEntryKind.Approved, 0);
}
