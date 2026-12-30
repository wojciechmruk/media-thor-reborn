using PhotoChronicles.Core.Calendar;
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
        Assert.Equal([new(1, "_To_Review/a.jpg", PlanStatus.MissingDate)], Build(File(1, "a.jpg", null)));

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
            [new(1, "_To_Review/a.thm", PlanStatus.MissingDate)], Build(File(1, "a.thm", null, 99)));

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
    public void Build_FolderWithName_NamesTheDay() =>
        Assert.Equal(
            [new(1, "2025/07/2025-07-28_Nad_morzem/a.jpg", PlanStatus.Ok, null, "Nad morzem")],
            Build(File(1, "a.jpg", Day) with { Label = Label("Nad morzem") }));

    [Fact]
    public void Build_FolderWithPeriod_KeepsItTogetherOnlyForItsDays()
    {
        var label = Label("Morze") with { FirstDay = new DateOnly(2025, 7, 27), LastDay = new DateOnly(2025, 7, 29) };

        Assert.Equal(
            ["2025/07/2025-07-27_29_Morze/a.jpg", "2025/08/2025-08-28_Morze/b.jpg"],
            Build(File(1, "a.jpg", Day) with { Label = label }, File(2, "b.jpg", Day.AddMonths(1)) with { Label = label })
                .Select(item => item.TargetPath));
    }

    [Theory]
    [InlineData("Morze", false, "2025/07/2025-07-27_29_Siemiany/a.jpg")]
    [InlineData("Morze", true, "2025/07/2025-07-28_Morze/a.jpg")]
    [InlineData("", true, "2025/07/2025-07-27_29_Siemiany/a.jpg")]
    public void Build_EventAndFolderName_ManualNameWinsThenEvent(string name, bool isManual, string expected) =>
        Assert.Equal(
            expected,
            PlanBuilder.Build(
                [File(1, "a.jpg", Day) with { Label = Label(name) with { IsManual = isManual } }],
                Rules with { Events = [Event(7, "Siemiany")] })[0].TargetPath);

    [Fact]
    public void Build_KeptFolder_GoesWholeWithNameAndSubfolders()
    {
        var root = Path.GetFullPath("/photos/Ślub Kasi");

        var plan = PlanBuilder.Build(
            [
                Kept(File(1, "b.jpg", Day.AddYears(1)), root, "Kościół"),
                Kept(File(2, "a.jpg", Day) with { DeviceAlias = "Phone" }, root),
                Kept(File(3, "scan.jpg", null), root),
                Kept(File(4, "scan.jpg", null), root),
            ],
            Rules with { Events = [Event(7, "Siemiany")], Layout = TargetLayout.SingleFolder });

        Assert.Equal(
            [
                new(1, "2025/07/Slub_Kasi/Kosciol/b.jpg", PlanStatus.Ok, null, "Ślub Kasi"),
                new(2, "2025/07/Slub_Kasi/a.jpg", PlanStatus.Ok, null, "Ślub Kasi"),
                new(3, "2025/07/Slub_Kasi/scan.jpg", PlanStatus.Ok, null, "Ślub Kasi"),
                new(4, "2025/07/Slub_Kasi/scan_2.jpg", PlanStatus.Conflict, null, "Ślub Kasi"),
            ],
            plan);
    }

    [Fact]
    public void Build_KeptFolderWithDateInName_UsesThatDate() =>
        Assert.Equal(
            "2026/03/2026-03-08-Portlaoise-bowling/a.jpg",
            Build(Kept(File(1, "a.jpg", Day), Path.GetFullPath("/photos/2026-03-08-Portlaoise-bowling")))[0].TargetPath);

    [Fact]
    public void Build_KeptFolderWithoutAnyDate_GoesToReview() =>
        Assert.Equal(PlanStatus.MissingDate, Build(Kept(File(1, "a.jpg", null), Path.GetFullPath("/photos/x")))[0].Status);

    [Fact]
    public void KeptFolders_Find_ReturnsTheClosestInsideTheSource()
    {
        var root = Path.GetFullPath("/photos");
        string[] kept = [Path.Combine(root, "a"), Path.Combine(root, "a", "b"), Path.GetFullPath("/")];

        Assert.Equal(kept[1], KeptFolders.Find(Path.Combine(root, "a", "b", "x.jpg"), root, kept));
        Assert.Equal(kept[0], KeptFolders.Find(Path.Combine(root, "a", "bc", "x.jpg"), root, kept));
        Assert.Null(KeptFolders.Find(Path.Combine(root, "x.jpg"), root, kept));
    }

    [Fact]
    public void Build_Place_IsUsedOnlyWithoutBetterName()
    {
        var file = File(1, "a.jpg", Day) with { Place = "Łeba" };

        Assert.Equal([new(1, "2025/07/2025-07-28_Leba/a.jpg", PlanStatus.Ok, null, "Łeba")], Build(file));
        Assert.Equal("2025/07/2025-07-28_Morze/a.jpg", Build(file with { Label = Label("Morze") })[0].TargetPath);
        Assert.Equal(
            [new(1, "2025/07/2025-07-27_29_Siemiany/a.jpg", PlanStatus.Ok, 7)],
            PlanBuilder.Build([file], Rules with { Events = [Event(7, "Siemiany")] }));
    }

    [Fact]
    public void Build_IdenticalFiles_PrefersTheOneFromNamedFolder() =>
        Assert.Equal(
            [PlanStatus.Duplicate, PlanStatus.Ok],
            Build(
                File(1, "a.jpg", Day) with { Sha256 = "x" },
                File(2, "a (copy).jpg", Day) with { Sha256 = "x", Label = Label("Morze") }).Select(item => item.Status));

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

    private static PlanInput Kept(PlanInput file, string folder, string subfolder = "") =>
        file with { KeptFolder = folder, Path = Path.Combine(folder, subfolder, file.FileName) };

    private static FolderLabel Label(string name) => new("/photos/folder", name, IsManual: false);

    private static CalendarEntry Event(long id, string title) => new(
        id, new DateOnly(2025, 7, 27), new DateOnly(2025, 7, 29), null, null, title, "", null,
        CalendarEntryKind.Approved, 0);
}
