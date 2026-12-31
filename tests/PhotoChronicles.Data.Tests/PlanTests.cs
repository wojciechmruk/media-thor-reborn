using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;
using PhotoChronicles.Core.Planning;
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
        Assert.Equal(
            "original (copy).jpg", Assert.Single(items.Values, item => item.Status == PlanStatus.Duplicate).FileName);
        var planned = TestMediaCatalog.All.Where(testCase => items[testCase.RelativePath].Status != PlanStatus.Duplicate);
        Assert.All(planned, testCase => Assert.StartsWith(
            FormattableString.Invariant($"{testCase.Expected.Date:yyyy}/{testCase.Expected.Date:MM}/{testCase.Expected.Date:yyyy-MM-dd}"),
            items[testCase.RelativePath].TargetPath));
        Assert.Distinct(
            planned.Select(testCase => items[testCase.RelativePath].TargetPath), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rebuild_FolderName_IsUsedUntilTheUserChangesIt()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_source, "02", "wakacje_nad_morzem")).FullName;
        File.WriteAllText(Path.Combine(folder, "IMG_20250728_091643.jpg"), "photo");
        var names = _services.GetRequiredService<IFolderNameRepository>();

        await AssertPlannedAsync("Wakacje nad morzem", "2025/07/2025-07-28_Wakacje_nad_morzem/IMG_20250728_091643.jpg");
        await names.SetAsync(folder, " Łeba ");
        await AssertPlannedAsync("Łeba", "2025/07/2025-07-28_Leba/IMG_20250728_091643.jpg");
        await names.SetAsync(folder, "");
        await AssertPlannedAsync("", "2025/07/2025-07-28/IMG_20250728_091643.jpg");
        await names.SetAsync(folder, null);
        await AssertPlannedAsync("Wakacje nad morzem", "2025/07/2025-07-28_Wakacje_nad_morzem/IMG_20250728_091643.jpg");

        async Task AssertPlannedAsync(string name, string target)
        {
            await ScanAndPlanAsync();
            var item = (await Plan.GetPlanAsync(_source)).Single();
            Assert.Equal((name, target), (item.EventName, item.TargetPath));
        }
    }

    [Fact]
    public async Task Rebuild_KeptFolder_IsNotSplitUntilReleased()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_source, "Wakacje", "dzien 2")).Parent!.FullName;
        File.WriteAllText(Path.Combine(folder, "IMG_20250728_091643.jpg"), "first day");
        File.WriteAllText(Path.Combine(folder, "dzien 2", "IMG_20250729_091643.jpg"), "second day");
        var names = _services.GetRequiredService<IFolderNameRepository>();

        await names.SetKeptAsync(folder, true);
        await names.SetKeptAsync(folder, true);
        await ScanAndPlanAsync();
        Assert.Equal(
            ["2025/07/Wakacje/IMG_20250728_091643.jpg", "2025/07/Wakacje/dzien_2/IMG_20250729_091643.jpg"],
            (await Plan.GetPlanAsync(_source)).Select(item => item.TargetPath));

        await names.SetKeptAsync(folder, false);
        await ScanAndPlanAsync();
        Assert.All(await Plan.GetPlanAsync(_source), item => Assert.Contains("_Wakacje/", item.TargetPath));
    }

    [Fact]
    public async Task Settings_Language_IsRemembered()
    {
        var settings = _services.GetRequiredService<ISettingsRepository>();
        Assert.Null(await settings.GetLanguageAsync());

        await settings.SetLanguageAsync("en");

        Assert.Equal("en", await settings.GetLanguageAsync());
        Assert.Equal(TargetLayout.DeviceSubfolders, await settings.GetLayoutAsync());
    }

    [Fact]
    public async Task Rebuild_KnownPlace_NamesPhotosWithoutBetterName()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_source, "02")).FullName;
        TestMediaWriter.Write(_source, Case("gps/north-east.jpg"));
        File.Move(Path.Combine(_source, "gps", "north-east.jpg"), Path.Combine(folder, "a.jpg"));
        File.WriteAllText(Path.Combine(folder, "IMG_20250801_180000.jpg"), "no position, the same day");
        await ScanAndPlanAsync();
        var point = (await Plan.GetPlanAsync(_source)).Select(item => item.Location).OfType<GeoPoint>().Single();
        var places = _services.GetRequiredService<IPlaceRepository>();

        await places.SaveAsync(new KnownPlace(PlaceBook.Blur(point), "Łomianki", "pl", "test"));
        await places.SaveAsync(new KnownPlace(PlaceBook.Blur(point), "Śródmieście", "pl", KnownPlace.ManualSource));
        await ScanAndPlanAsync();

        Assert.Single(await places.GetAsync());
        Assert.All(await Plan.GetPlanAsync(_source), item =>
        {
            Assert.Equal("Śródmieście", item.EventName);
            Assert.StartsWith("2025/08/2025-08-01_Srodmiescie/", item.TargetPath);
        });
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
        await Devices.SaveAsync(Phone with { ClockOffset = TimeSpan.FromHours(1) });
        var id = (await Plan.GetPlanAsync(_source)).Single().Id;

        await Plan.SetDateAsync(id, new DateCandidate(DateSource.Manual, new DateTime(1999, 12, 31, 23, 30, 0)));
        await ScanAndPlanAsync();

        var item = (await Plan.GetPlanAsync(_source)).Single();
        Assert.Equal((DateSource.Manual, "1999/12/1999-12-31_Basic/Phone/IMG_20250728_091643.jpg"), (item.DateSource, item.TargetPath));
        Assert.Contains(await Plan.GetDatesAsync(id), date => date.Source == DateSource.ExifOriginal);
    }

    [Fact]
    public async Task Rebuild_NameExistsInTarget_IsConflict()
    {
        var target = Path.Combine(TempPath, "target");
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        Directory.CreateDirectory(Path.Combine(target, "2025", "07", "2025-07-28_Basic"));
        File.WriteAllText(Path.Combine(target, "2025", "07", "2025-07-28_Basic", "IMG_20250728_091643.jpg"), "other");

        await ScanAndPlanAsync(target);

        var item = (await Plan.GetPlanAsync(_source)).Single();
        Assert.Equal(
            (PlanStatus.Conflict, "2025/07/2025-07-28_Basic/IMG_20250728_091643_2.jpg"), (item.Status, item.TargetPath));
    }

    [Fact]
    public async Task SetIncluded_False_IsRemembered()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        await ScanAndPlanAsync();

        await Plan.SetIncludedAsync([(await Plan.GetPlanAsync(_source)).Single().Id], false);
        await ScanAndPlanAsync();

        Assert.False((await Plan.GetPlanAsync(_source)).Single().IncludedInPlan);
    }

    [Fact]
    public async Task Rebuild_NamedDevice_RecognizesPhotosByExifAndVideosByName()
    {
        TestMediaWriter.Write(_source, Case("basic/IMG_20250728_091643.jpg"));
        TestMediaWriter.Write(_source, Case("time-zone/VID_20250728_123024.mp4"));
        TestMediaWriter.Write(_source, Case("time-zone/DJI_0001.MP4"));
        await ScanAndPlanAsync();
        Assert.Equal("Xiaomi · 2311DRK48G", Assert.Single(await Devices.GetUnknownDevicesAsync()).RawName);

        await Devices.SaveAsync(Phone);
        await ScanAndPlanAsync();

        Assert.Empty(await Devices.GetUnknownDevicesAsync());
        Assert.Equal(2, Assert.Single(await Devices.GetDevicesAsync()).FileCount);
        Assert.Equal(
            ["", "Phone", "Phone"], (await Plan.GetPlanAsync(_source)).Select(item => item.DeviceAlias).Order());
    }

    [Fact]
    public async Task Rebuild_ClockOffset_MovesFileToTheRightDay()
    {
        TestMediaWriter.Write(_source, Case("time-zone/after-midnight.jpg"));
        await Devices.SaveAsync(Phone with { ClockOffset = TimeSpan.FromHours(-1) });

        await ScanAndPlanAsync();

        Assert.StartsWith("2025/07/2025-07-28_Time_zone/", (await Plan.GetPlanAsync(_source)).Single().TargetPath);
    }

    [Fact]
    public async Task Rebuild_ApprovedEvent_NamesFolderAndCountsFiles()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        var calendar = _services.GetRequiredService<ICalendarRepository>();
        var day = new DateOnly(2025, 7, 28);
        await calendar.SaveAsync(new(0, day, day, null, null, "", "Siemiany", null, CalendarEntryKind.Approved, 0));

        await ScanAndPlanAsync();

        Assert.Equal(
            "2025/07/2025-07-28_Siemiany/IMG_20250728_091643.jpg", (await Plan.GetPlanAsync(_source)).Single().TargetPath);
        Assert.Equal(1, Assert.Single(await calendar.GetEntriesAsync(day, day)).FileCount);
    }

    [Fact]
    public async Task Layout_Saved_IsUsedByPlan()
    {
        TestMediaWriter.Write(_source, TestMediaCatalog.All[0]);
        await _services.GetRequiredService<ISettingsRepository>().SetLayoutAsync(TargetLayout.SingleFolder);

        await ScanAndPlanAsync();

        Assert.Equal("2025/07/2025-07-28_Basic/2025-07-28_091643.jpg", (await Plan.GetPlanAsync(_source)).Single().TargetPath);
    }

    private static DeviceProfile Phone { get; } =
        new(0, "Xiaomi", "2311DRK48G", "vid_*", "Phone", DeviceCategory.Phone, TimeSpan.Zero, 0);

    private IDeviceRepository Devices => _services.GetRequiredService<IDeviceRepository>();

    private static TestMediaCase Case(string path) => TestMediaCatalog.All.Single(item => item.RelativePath == path);

    private async Task ScanAndPlanAsync(string? target = null)
    {
        await _services.GetRequiredService<IFolderScanner>().ScanAsync(_source);
        await _services.GetRequiredService<IPlanner>().RebuildAsync(_source, target);
    }
}
