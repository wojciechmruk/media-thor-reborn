using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Tests.Planning;

public class PlanFilterRulesTests
{
    private static readonly IReadOnlyList<PlanItem> Items =
    [
        Item(1, PlanStatus.Ok),
        Item(2, PlanStatus.MultipleLocationsInDay),
        Item(3, PlanStatus.MissingDate),
        Item(4, PlanStatus.Duplicate),
        Item(5, PlanStatus.Conflict),
    ];

    [Fact]
    public void All_MatchesEveryItem()
    {
        Assert.Equal(Items.Count, PlanFilterRules.Count(PlanFilter.All, Items));
    }

    [Fact]
    public void Duplicates_IncludesDuplicateAndConflict()
    {
        var ids = PlanFilterRules.Apply(PlanFilter.Duplicates, Items).Select(item => item.Id);

        Assert.Equal([4L, 5L], ids);
    }

    [Theory]
    [InlineData(PlanFilter.Ok, 1L)]
    [InlineData(PlanFilter.MultipleLocationsInDay, 2L)]
    [InlineData(PlanFilter.MissingDate, 3L)]
    public void SingleStatusFilters_MatchOnlyTheirStatus(PlanFilter filter, long expectedId)
    {
        var ids = PlanFilterRules.Apply(filter, Items).Select(item => item.Id).ToList();

        Assert.Equal([expectedId], ids);
    }

    private static PlanItem Item(long id, PlanStatus status) => new(
        id, $"file-{id}.jpg", $"/src/file-{id}.jpg", MediaKind.Photo, 1, "hash",
        null, "test", "alias", "model", "event", "target", status, true, null, TimeSpan.Zero);
}
