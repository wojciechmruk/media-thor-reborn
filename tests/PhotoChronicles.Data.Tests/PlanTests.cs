using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.TestMedia;

namespace PhotoChronicles.Data.Tests;

/// <summary>The whole path from files on disk to the plan, composed as in the app.</summary>
public sealed class PlanTests : DatabaseTest
{
    private readonly ServiceProvider _services;
    private readonly string _source;

    public PlanTests()
    {
        _services = new ServiceCollection()
            .AddPhotoChroniclesCore()
            .AddPhotoChroniclesData(Path.Combine(TempPath, "nested", "library.db"))
            .BuildServiceProvider();
        _source = Directory.CreateDirectory(Path.Combine(TempPath, "source")).FullName;
    }

    private IPlanRepository Plan => _services.GetRequiredService<IPlanRepository>();

    [Fact]
    public async Task Rebuild_AllSyntheticFiles_PlansThemByExpectedDay()
    {
        foreach (var testCase in TestMediaCatalog.All)
        {
            TestMediaWriter.Write(_source, testCase);
        }

        await ScanAndPlanAsync();

        var items = (await Plan.GetPlanAsync(_source)).ToDictionary(
            item => Path.GetRelativePath(_source, item.SourcePath).Replace('\\', '/'));
        Assert.Equal(TestMediaCatalog.All.Count, items.Count);
        Assert.All(TestMediaCatalog.All, testCase => Assert.StartsWith(
            $"{testCase.Expected.Date:yyyy/MM/yyyy-MM-dd}/", items[testCase.RelativePath].TargetPath));
        Assert.Distinct(items.Values.Select(item => item.TargetPath), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetPlan_OtherSourceFolder_IsNotShown()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        await ScanAndPlanAsync();

        Assert.Empty(await Plan.GetPlanAsync(_source + "2"));
    }

    [Fact]
    public async Task SetDate_Manual_MovesFileAndIgnoresClockOffset()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        await ScanAndPlanAsync();
        Execute("""
            INSERT INTO device_profiles (id, make, model, alias, category, clock_offset_seconds)
            VALUES (1, 'Xiaomi', '2311DRK48G', 'Phone', 'phone', 3600);
            UPDATE files SET device_profile_id = 1;
            """);
        var id = (await Plan.GetPlanAsync(_source)).Single().Id;

        await Plan.SetDateAsync(id, new DateCandidate(DateSource.Manual, new DateTime(1999, 12, 31, 23, 30, 0)));
        await ScanAndPlanAsync();

        var item = (await Plan.GetPlanAsync(_source)).Single();
        Assert.Equal((DateSource.Manual, "1999/12/1999-12-31/IMG_20250728_091643.jpg"), (item.DateSource, item.TargetPath));
        Assert.Contains(await Plan.GetDatesAsync(id), date => date.Source == DateSource.ExifOriginal);
    }

    [Fact]
    public async Task Rebuild_NameExistsInTarget_IsConflict()
    {
        var target = Path.Combine(TempPath, "target");
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        Directory.CreateDirectory(Path.Combine(target, "2025", "07", "2025-07-28"));
        File.WriteAllText(Path.Combine(target, "2025", "07", "2025-07-28", "IMG_20250728_091643.jpg"), "other");

        await ScanAndPlanAsync(target);

        var item = (await Plan.GetPlanAsync(_source)).Single();
        Assert.Equal(
            (PlanStatus.Conflict, "2025/07/2025-07-28/IMG_20250728_091643_2.jpg"), (item.Status, item.TargetPath));
    }

    [Fact]
    public async Task SetIncluded_False_IsRemembered()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        await ScanAndPlanAsync();

        await Plan.SetIncludedAsync((await Plan.GetPlanAsync(_source)).Single().Id, false);
        await ScanAndPlanAsync();

        Assert.False((await Plan.GetPlanAsync(_source)).Single().IncludedInPlan);
    }

    private async Task ScanAndPlanAsync(string? target = null)
    {
        await _services.GetRequiredService<IFolderScanner>().ScanAsync(_source);
        await _services.GetRequiredService<IPlanner>().RebuildAsync(_source, target);
    }
}
