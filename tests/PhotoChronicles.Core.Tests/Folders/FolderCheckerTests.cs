using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Tests.Folders;

public sealed class FolderCheckerTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly FolderChecker _checker = new();

    [Fact]
    public void Check_SeparateFolders_FindsNoProblemAndLeavesNoFiles()
    {
        var source = Create("photos");
        var target = Create("photos2");

        Assert.Null(_checker.Check(FolderRole.Source, source, target));
        Assert.Null(_checker.Check(FolderRole.Target, target, source));
        Assert.Null(_checker.Check(FolderRole.Target, target, ""));
        Assert.Empty(Directory.GetFileSystemEntries(target));
    }

    [Theory]
    [InlineData("photos")]
    [InlineData("~/photos")]
    public void Check_RelativePath_IsRejected(string path) =>
        Assert.Equal(FolderProblem.NotAbsolute, _checker.Check(FolderRole.Source, path, ""));

    [Fact]
    public void Check_MissingFolderOrFile_IsNotFound()
    {
        var file = _temp.Write("a.jpg", 1);

        Assert.Equal(FolderProblem.NotFound, _checker.Check(FolderRole.Source, Path.Combine(_temp.Root, "none"), ""));
        Assert.Equal(FolderProblem.NotFound, _checker.Check(FolderRole.Source, file, ""));
    }

    [Fact]
    public void Check_SameOrNestedFolders_Overlap()
    {
        var parent = Create("archive");
        var child = Create("archive/import");

        Assert.Equal(FolderProblem.Overlapping, _checker.Check(FolderRole.Source, parent, parent));
        Assert.Equal(FolderProblem.Overlapping, _checker.Check(FolderRole.Source, parent, child));
        Assert.Equal(FolderProblem.Overlapping, _checker.Check(FolderRole.Target, parent, child));
    }

    [Fact]
    public void Check_FolderWithoutPermissions_IsRejected()
    {
        // Windows has no Unix permissions, and the administrator bypasses them.
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return;
        }

        var folder = Create("locked");
        try
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            Assert.Null(_checker.Check(FolderRole.Source, folder, ""));
            Assert.Equal(FolderProblem.NotWritable, _checker.Check(FolderRole.Target, folder, ""));

            File.SetUnixFileMode(folder, UnixFileMode.None);
            Assert.Equal(FolderProblem.NotReadable, _checker.Check(FolderRole.Source, folder, ""));
        }
        finally
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    public void Dispose() => _temp.Dispose();

    private string Create(string name) => Directory.CreateDirectory(Path.Combine(_temp.Root, name)).FullName;
}
