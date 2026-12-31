using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Models;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class PlanStateTests : IAsyncLifetime
{
    private readonly ServiceProvider _services =
        new ServiceCollection().AddPhotoChroniclesUi().AddSampleData().BuildServiceProvider();

    private PlanState _plan = null!;

    public async Task InitializeAsync()
    {
        _plan = _services.CreateScope().ServiceProvider.GetRequiredService<PlanState>();
        await _plan.LoadAsync("/photos");
    }

    public async Task DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public void SetGrouped_On_PutsHeadingBeforeFilesOfEachDay()
    {
        _plan.SetGrouped(true);

        var headings = Headings();
        Assert.True(headings.Count > 1);
        Assert.Equal(headings.OrderBy(row => row.Group.Day ?? DateOnly.MaxValue), headings);
        Assert.Equal(_plan.Visible.Count, Files().Count);
        Assert.IsType<PlanRow.Heading>(_plan.Rows[0]);
    }

    [Fact]
    public async Task SetIncluded_OneDay_LeavesOnlyThatDaySelected()
    {
        _plan.SetGrouped(true);
        var day = Headings()[0].Group;

        await _plan.SetIncludedAsync(_plan.Visible, false);
        await _plan.SetIncludedAsync(day.Items, true);

        Assert.Equal(
            day.Items.Select(item => item.Id).Order(),
            _plan.Items.Where(item => item.IncludedInPlan).Select(item => item.Id).Order());
        Assert.True(Headings()[0].Group.IsIncluded);
        Assert.False(Headings()[1].Group.IsIncluded);
        Assert.False(_plan.IsVisibleIncluded);
    }

    [Fact]
    public void ToggleGroup_Twice_HidesAndShowsFiles()
    {
        _plan.SetGrouped(true);
        var day = Headings()[0].Group;

        _plan.ToggleGroup(day.Day);
        Assert.Equal(_plan.Visible.Count - day.Items.Count, Files().Count);

        _plan.ToggleGroup(day.Day);
        Assert.Equal(_plan.Visible.Count, Files().Count);
    }

    private List<PlanRow.Heading> Headings() => _plan.Rows.OfType<PlanRow.Heading>().ToList();

    private List<PlanItem> Files() => _plan.Rows.OfType<PlanRow.File>().Select(row => row.Item).ToList();
}
