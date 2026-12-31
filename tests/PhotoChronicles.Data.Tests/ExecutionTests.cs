using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Data.Tests;

/// <summary>Real files in a temporary folder: carrying out the plan and undoing it.</summary>
public sealed class ExecutionTests : DatabaseTest
{
    private const string SortedPhoto = "_Sorted/2025/07/2025-07-28/IMG_20250728_091643.jpg";

    private readonly ServiceProvider _services;
    private readonly string _source;

    public ExecutionTests()
    {
        _services = new ServiceCollection()
            .AddPhotoChroniclesCore()
            .AddPhotoChroniclesData(Path.Combine(TempPath, "nested", "library.db"))
            .BuildServiceProvider();
        _source = Directory.CreateDirectory(Path.Combine(TempPath, "source")).FullName;
    }

    private string Target => WorkFolders.DefaultTarget(_source);

    private IPlanRepository Plan => _services.GetRequiredService<IPlanRepository>();

    private IExecutor Executor => _services.GetRequiredService<IExecutor>();

    private IExecutionRepository Log => _services.GetRequiredService<IExecutionRepository>();

    [Fact]
    public async Task Execute_Move_MovesPhotoAndPutsDuplicateAside()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();

        var result = await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);

        Assert.Empty(result.Failures);
        Assert.Equal((1, 1), (result.SortedFiles, result.SetAsideFiles));
        Assert.Equal(["_Duplicates/copies/IMG_20250728_091643 (1).jpg", SortedPhoto], Files());
        Assert.False(Directory.Exists(Path.Combine(_source, "telefon")));
        Assert.Equal("photo", Read(SortedPhoto));
    }

    [Fact]
    public async Task Execute_Copy_LeavesOriginalsInPlace()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();

        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Copy);

        Assert.Equal([SortedPhoto, "copies/IMG_20250728_091643 (1).jpg", "telefon/IMG_20250728_091643.jpg"], Files());
    }

    [Fact]
    public async Task Execute_SecondTime_CopiesNothing()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();
        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Copy);
        await ScanAndPlanAsync();

        var result = await Executor.ExecuteAsync(_source, Target, ExecutionMode.Copy);

        Assert.Equal(0, result.SortedFiles);
        Assert.Equal(3, Files().Count);
    }

    [Fact]
    public async Task Execute_UncheckedFile_IsNotTouched()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        await Plan.SetIncludedAsync([(await Plan.GetPlanAsync(_source)).Single().Id], false);

        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);

        Assert.Equal(["IMG_20250728_091643.jpg"], Files());
    }

    [Fact]
    public async Task Execute_FileChangedAfterScan_FailsAloneAndStaysInPlace()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        Add("IMG_20250729_091643.jpg", "other");
        await ScanAndPlanAsync();
        Add("IMG_20250728_091643.jpg", "edited");

        var result = await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);

        Assert.Equal((1, 0, 1), (result.SortedFiles, result.SetAsideFiles, result.Failures.Count));
        Assert.Equal(["IMG_20250728_091643.jpg", "_Sorted/2025/07/2025-07-29/IMG_20250729_091643.jpg"], Files());
    }

    [Fact]
    public async Task Execute_FailedMove_LeavesItsDuplicateInPlace()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();
        Add(SortedPhoto, "somebody else's file");

        var result = await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);

        Assert.Single(result.Failures);
        Assert.Equal([SortedPhoto, "copies/IMG_20250728_091643 (1).jpg", "telefon/IMG_20250728_091643.jpg"], Files());
        Assert.Equal("somebody else's file", Read(SortedPhoto));
    }

    [Fact]
    public async Task Execute_Cancelled_KeepsFinishedFilesAndCanBeUndone()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        Add("IMG_20250729_091643.jpg", "other");
        await ScanAndPlanAsync();
        using var cancellation = new CancellationTokenSource();
        var progress = new CancelAfterFirst(cancellation);

        var result = await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move, progress, cancellation.Token);

        Assert.Equal((true, 1), (result.IsCancelled, result.SortedFiles));
        await Executor.UndoAsync((await Log.GetLastSessionAsync())!);
        Assert.Equal(["IMG_20250728_091643.jpg", "IMG_20250729_091643.jpg"], Files());
    }

    [Fact]
    public async Task Undo_BringsEverythingBackAndPlanIsTheSame()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();
        var before = await Plan.GetPlanAsync(_source);
        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);

        var result = await Executor.UndoAsync((await Log.GetLastSessionAsync())!);
        await ScanAndPlanAsync();

        Assert.Equal((2, 0, 0), (result.RestoredFiles, result.RemovedCopies, result.Failures.Count));
        Assert.False(Directory.Exists(Path.Combine(_source, WorkFolders.DuplicatesName)) || Directory.Exists(Target));
        Assert.Equal(["copies/IMG_20250728_091643 (1).jpg", "telefon/IMG_20250728_091643.jpg"], Files());
        Assert.Equal(before.Select(Summary), (await Plan.GetPlanAsync(_source)).Select(Summary));
        Assert.Null(await Log.GetLastSessionAsync());

        static object Summary(PlanItem item) => (item.Id, item.SourcePath, item.TargetPath, item.Status);
    }

    [Fact]
    public async Task Undo_EditedCopy_IsKeptAndReported()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Copy);
        Add(SortedPhoto, "edited");

        var result = await Executor.UndoAsync((await Log.GetLastSessionAsync())!);

        Assert.Single(result.Failures);
        Assert.Equal(["IMG_20250728_091643.jpg", SortedPhoto], Files());
        Assert.Equal(SessionStatus.PartiallyUndone, (await Log.GetLastSessionAsync())?.Status);
    }

    [Fact]
    public async Task Undo_OriginalLost_KeepsTheOnlyCopy()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Copy);
        File.Delete(Path.Combine(_source, "IMG_20250728_091643.jpg"));

        await Executor.UndoAsync((await Log.GetLastSessionAsync())!);

        Assert.Equal([SortedPhoto], Files());
    }

    [Fact]
    public async Task Undo_InterruptedBeforeTouchingDisk_LosesNothing()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        var item = (await Log.GetItemsAsync(_source)).Single();
        var session = await Log.StartSessionAsync(ExecutionMode.Move, _source, Target, 1);
        await Log.BeginActionAsync(session, FileActionKind.Move, item, Path.Combine(_source, SortedPhoto));
        await Log.BeginActionAsync(session, FileActionKind.SetAside, item, Path.Combine(_source, "_Duplicates", "a.jpg"));

        var result = await Executor.UndoAsync((await Log.GetLastSessionAsync())!);

        Assert.Equal((0, 0, 0), (result.RestoredFiles, result.RemovedCopies, result.Failures.Count));
        Assert.Equal(["IMG_20250728_091643.jpg"], Files());
    }

    [Fact]
    public async Task Undo_InterruptedBetweenDisks_RemovesCopyAndKeepsOriginal()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        var item = (await Log.GetItemsAsync(_source)).Single();
        var session = await Log.StartSessionAsync(ExecutionMode.Move, _source, Target, 1);
        await Log.BeginActionAsync(session, FileActionKind.Move, item, Path.Combine(_source, SortedPhoto));
        Add(SortedPhoto, "photo");

        var result = await Executor.UndoAsync((await Log.GetLastSessionAsync())!);

        Assert.Empty(result.Failures);
        Assert.Equal(["IMG_20250728_091643.jpg"], Files());
    }

    [Fact]
    public async Task Undo_MovedFileEditedLater_ComesBackWithChanges()
    {
        Add("IMG_20250728_091643.jpg", "photo");
        await ScanAndPlanAsync();
        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);
        Add(SortedPhoto, "edited");

        await Executor.UndoAsync((await Log.GetLastSessionAsync())!);

        Assert.Equal(["IMG_20250728_091643.jpg"], Files());
        Assert.Equal("edited", Read("IMG_20250728_091643.jpg"));
    }

    [Fact]
    public async Task Execute_MoveVideo_TakesCompanionsAlong()
    {
        Add("GX010001_20250728_091643.MP4", "video");
        Add("GX010001_20250728_091643.THM", "thumbnail");
        await ScanAndPlanAsync();

        await Executor.ExecuteAsync(_source, Target, ExecutionMode.Move);
        await ScanAndPlanAsync();

        Assert.All(Files(), file => Assert.StartsWith("_Sorted/2025/07/2025-07-28/GX010001", file));
        Assert.Equal(2, Files().Count);
        Assert.Empty(await Plan.GetPlanAsync(_source));
    }

    [Fact]
    public async Task SetPreferred_LongerName_IsKeptInsteadOfTheShortest()
    {
        AddPhotoWithDuplicate();
        await ScanAndPlanAsync();
        var duplicate = (await Plan.GetPlanAsync(_source)).Single(item => item.Status == PlanStatus.Duplicate);

        await Plan.SetPreferredAsync(duplicate.Id);
        await ScanAndPlanAsync();

        var items = await Plan.GetPlanAsync(_source);
        Assert.NotEqual(PlanStatus.Duplicate, items.Single(item => item.Id == duplicate.Id).Status);
        Assert.Equal(PlanStatus.Duplicate, items.Single(item => item.Id != duplicate.Id).Status);
    }

    private void AddPhotoWithDuplicate()
    {
        Add("telefon/IMG_20250728_091643.jpg", "photo");
        Add("copies/IMG_20250728_091643 (1).jpg", "photo");
    }

    private void Add(string relativePath, string content)
    {
        var path = Path.Combine(_source, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private string Read(string relativePath) => File.ReadAllText(Path.Combine(_source, relativePath));

    private List<string> Files() => Directory
        .EnumerateFiles(_source, "*", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(_source, path).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)
        .ToList();

    private async Task ScanAndPlanAsync()
    {
        await _services.GetRequiredService<IFolderScanner>().ScanAsync(_source);
        await _services.GetRequiredService<IPlanner>().RebuildAsync(_source, Target);
    }

    private sealed class CancelAfterFirst(CancellationTokenSource cancellation) : IProgress<ExecutionProgress>
    {
        public void Report(ExecutionProgress value) => cancellation.Cancel();
    }
}
