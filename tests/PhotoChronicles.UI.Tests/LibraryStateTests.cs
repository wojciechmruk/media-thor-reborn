using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Scanning;
using PhotoChronicles.UI.Sample;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class LibraryStateTests : IDisposable
{
    private readonly StubLibrary _library = new();
    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;

    public LibraryStateTests()
    {
        _services = new ServiceCollection()
            .AddPhotoChroniclesUi()
            .AddSampleData()
            .AddSingleton<IFolderScanner>(_library)
            .AddSingleton<IPlanner>(_library)
            .BuildServiceProvider();
        _scope = _services.CreateScope();
    }

    private LibraryState State => _scope.ServiceProvider.GetRequiredService<LibraryState>();

    private PlanState Plan => _scope.ServiceProvider.GetRequiredService<PlanState>();

    private WorkspaceState Workspace => _scope.ServiceProvider.GetRequiredService<WorkspaceState>();

    [Fact]
    public async Task Load_RestoredFolders_ShowsPlan()
    {
        await State.LoadAsync();

        Assert.True(State.CanScan);
        Assert.NotEmpty(Plan.Items);
    }

    [Fact]
    public async Task Scan_Finished_ReportsResultAndRebuildsPlan()
    {
        await State.LoadAsync();
        _library.RebuildCount = 0;
        var seen = new List<int>();
        State.Changed += () => seen.Add(State.Progress?.ScannedFiles ?? -1);

        await State.ScanAsync();

        Assert.Equal(2, State.LastResult?.TotalFiles);
        Assert.Contains(2, seen);
        Assert.Equal(1, _library.RebuildCount);
        Assert.False(State.IsScanning);
    }

    [Fact]
    public async Task Scan_Failed_ShowsErrorAndAllowsNextTry()
    {
        await State.LoadAsync();
        _library.OnScan = _ => throw new DirectoryNotFoundException("gone");

        await State.ScanAsync();

        Assert.Equal("gone", State.Error);
        Assert.True(State.CanScan);
    }

    [Fact]
    public async Task CancelScan_StopsWithoutError()
    {
        await State.LoadAsync();
        _library.OnScan = token =>
        {
            State.CancelScan();
            token.ThrowIfCancellationRequested();
        };

        await State.ScanAsync();

        Assert.Equal((null, null, false), (State.Error, State.LastResult, State.IsScanning));
    }

    [Fact]
    public async Task Refresh_NoSource_ClearsList()
    {
        await State.LoadAsync();

        await Workspace.SetFolderAsync(FolderRole.Source, "");
        await State.RefreshAsync();

        Assert.Empty(Plan.Items);
        Assert.False(State.CanScan);
    }

    [Fact]
    public async Task SetSearch_Text_FiltersByFileName()
    {
        await State.LoadAsync();

        Plan.SetSearch(" gx0 ");

        Assert.Equal("GX010231.MP4", Assert.Single(Plan.Visible).FileName);
    }

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
    }

    private sealed class StubLibrary : IFolderScanner, IPlanner
    {
        public Action<CancellationToken>? OnScan { get; set; }

        public int RebuildCount { get; set; }

        public Task<ScanResult> ScanAsync(
            string root, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            OnScan?.Invoke(cancellationToken);
            progress?.Report(new ScanProgress(2, 1, 0));
            progress?.Report(new ScanProgress(2, 2, 0));
            return Task.FromResult(new ScanResult(1, 2, 2, 0, 0, 0, []));
        }

        public Task RebuildAsync(string sourceRoot, string? targetRoot, CancellationToken cancellationToken = default)
        {
            RebuildCount++;
            return Task.CompletedTask;
        }
    }
}
