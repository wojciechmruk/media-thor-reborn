using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Tests.Planning;

public sealed class PlanBuilderTests
{
    private static readonly DateTime Day = new(2025, 7, 28, 23, 30, 0);

    [Fact]
    public void Build_FileWithDate_GoesToDayFolder() =>
        Assert.Equal([new(1, "2025/07/2025-07-28/a.jpg", PlanStatus.Ok)], Build(new PlanInput(1, "a.jpg", Day)));

    [Fact]
    public void Build_FileWithoutDate_GoesToReviewFolder() =>
        Assert.Equal([new(1, "_Do_Weryfikacji/a.jpg", PlanStatus.MissingDate)], Build(new PlanInput(1, "a.jpg", null)));

    [Fact]
    public void Build_SameNames_GetSuffixesEvenWhenOnlyCaseDiffers() =>
        Assert.Equal(
            [
                new(1, "2025/07/2025-07-28/a.jpg", PlanStatus.Ok),
                new(2, "2025/07/2025-07-28/A_2.JPG", PlanStatus.Conflict),
                new(3, "2025/07/2025-07-28/a_3.jpg", PlanStatus.Conflict),
            ],
            Build(new(1, "a.jpg", Day), new(2, "A.JPG", Day), new(3, "a.jpg", Day)));

    [Fact]
    public void Build_NameTakenOnDisk_GetsSuffix() =>
        Assert.Equal(
            [new(1, "2025/07/2025-07-28/a_2.jpg", PlanStatus.Conflict)],
            PlanBuilder.Build([new(1, "a.jpg", Day)], path => path == "2025/07/2025-07-28/a.jpg"));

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
                new(1, "DJI_1.SRT", null, 2), new(2, "DJI_1.MP4", Day),
                new(3, "DJI_1.SRT", null, 4), new(4, "DJI_1.MP4", Day)));

    [Fact]
    public void Build_CompanionOfUnknownVideo_IsPlannedAlone() =>
        Assert.Equal(
            [new(1, "_Do_Weryfikacji/a.thm", PlanStatus.MissingDate)], Build(new PlanInput(1, "a.thm", null, 99)));

    private static IReadOnlyList<PlanDecision> Build(params PlanInput[] files) => PlanBuilder.Build(files, _ => false);
}
