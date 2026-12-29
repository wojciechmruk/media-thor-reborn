using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.UI.State;

namespace PhotoChronicles.UI.Tests;

public sealed class WorkspaceStateTests
{
    private static readonly string Photos = Path.GetFullPath("/photos");
    private static readonly string Archive = Path.GetFullPath("/archive");
    private static readonly string Missing = Path.GetFullPath("/missing");

    private readonly FakeFolders _folders = new();

    [Fact]
    public async Task Load_RecentFolders_RestoresTheLastOnes()
    {
        await _folders.AddAsync(FolderRole.Source, Photos);
        await _folders.AddAsync(FolderRole.Target, Archive);
        var state = Create();

        await state.LoadAsync();

        Assert.Equal((Photos, Archive), (state.Folder(FolderRole.Source).Path, state.Folder(FolderRole.Target).Path));
        Assert.True(state.IsReady);
    }

    [Fact]
    public async Task Load_FolderFromDisconnectedDrive_ShowsProblem()
    {
        await _folders.AddAsync(FolderRole.Source, Missing);
        var state = Create();

        await state.LoadAsync();

        Assert.Equal(FolderProblem.NotFound, state.Folder(FolderRole.Source).Problem);
        Assert.False(state.IsReady);
    }

    [Fact]
    public async Task SetFolder_PathWithQuotes_IsCleanedAndRemembered()
    {
        var state = Create();

        await state.SetFolderAsync(FolderRole.Source, $"  \"{Photos}{Path.DirectorySeparatorChar}\" ");

        Assert.Equal(Photos, state.Folder(FolderRole.Source).Path);
        Assert.Equal([Photos], state.Folder(FolderRole.Source).Recent);
    }

    [Fact]
    public async Task SetFolder_WrongPath_IsShownButNotRemembered()
    {
        var state = Create();

        await state.SetFolderAsync(FolderRole.Source, Missing);

        Assert.Equal((Missing, FolderProblem.NotFound),
            (state.Folder(FolderRole.Source).Path, state.Folder(FolderRole.Source).Problem));
        Assert.Empty(await _folders.GetAsync(FolderRole.Source));
    }

    [Fact]
    public async Task SetFolder_FixingOverlap_ClearsProblemOfTheOtherFolder()
    {
        var state = Create();
        await state.SetFolderAsync(FolderRole.Source, Photos);
        await state.SetFolderAsync(FolderRole.Target, Photos);
        Assert.Equal(FolderProblem.Overlapping, state.Folder(FolderRole.Source).Problem);

        await state.SetFolderAsync(FolderRole.Target, Archive);

        Assert.True(state.IsReady);
    }

    [Fact]
    public async Task TargetPath_NotChosen_IsDefaultFolderInsideSource()
    {
        var state = Create();

        await state.SetFolderAsync(FolderRole.Source, Photos);

        Assert.True(state.IsReady);
        Assert.Equal(Path.Combine(Photos, "_Sorted"), state.TargetPath);
    }

    [Fact]
    public async Task IsReady_DefaultTargetInReadOnlySource_IsFalse()
    {
        _folders.ReadOnlyPath = Photos;
        var state = Create();

        await state.SetFolderAsync(FolderRole.Source, Photos);
        Assert.Equal((false, FolderProblem.NotWritable), (state.IsReady, state.Folder(FolderRole.Target).Problem));

        await state.SetFolderAsync(FolderRole.Target, Archive);
        Assert.True(state.IsReady);
    }

    [Fact]
    public async Task SetFolder_EmptyText_ClearsSelection()
    {
        var state = Create();
        await state.SetFolderAsync(FolderRole.Source, Photos);

        await state.SetFolderAsync(FolderRole.Source, " ");

        Assert.Equal(("", null), (state.Folder(FolderRole.Source).Path, state.Folder(FolderRole.Source).Problem));
        Assert.False(state.IsReady);
    }

    private WorkspaceState Create() => new(_folders, _folders);

    private sealed class FakeFolders : IFolderChecker, IRecentFolderRepository
    {
        private readonly List<(FolderRole Role, string Path)> _recent = [];

        public string? ReadOnlyPath { get; set; }

        public FolderProblem? Check(FolderRole role, string path, string otherPath) =>
            path == Missing ? FolderProblem.NotFound
            : role == FolderRole.Target && path == ReadOnlyPath ? FolderProblem.NotWritable
            : path == otherPath ? FolderProblem.Overlapping
            : null;

        public Task<IReadOnlyList<string>> GetAsync(FolderRole role, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(
                _recent.Where(item => item.Role == role).Select(item => item.Path).ToList());

        public Task AddAsync(FolderRole role, string path, CancellationToken cancellationToken = default)
        {
            _recent.Remove((role, path));
            _recent.Insert(0, (role, path));
            return Task.CompletedTask;
        }
    }
}
