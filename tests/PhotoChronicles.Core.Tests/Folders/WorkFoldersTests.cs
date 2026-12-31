using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Tests.Folders;

public sealed class WorkFoldersTests
{
    private static readonly string Root = Path.GetFullPath("/photos");

    [Theory]
    [InlineData("a.jpg", true)]
    [InlineData("trip/a.jpg", true)]
    [InlineData("_Sorted/2025/a.jpg", false)]
    [InlineData("_Originals/trip/a.jpg", false)]
    [InlineData("_Duplicates/trip/a.jpg", false)]
    [InlineData("trip/_Sorted/a.jpg", false)]
    [InlineData("_Sorted_old/a.jpg", true)]
    public void IsSourceFile_SkipsFoldersOfTheApp(string path, bool expected) =>
        Assert.Equal(expected, WorkFolders.IsSourceFile(Path.Combine(Root, path), Root));

    [Fact]
    public void IsSourceFile_DuplicatesChosenAsSource_AreLoaded() =>
        Assert.True(WorkFolders.IsSourceFile(
            Path.Combine(WorkFolders.Duplicates(Root), "a.jpg"), WorkFolders.Duplicates(Root)));

    [Fact]
    public void Check_DefaultTarget_IsNotOverlapping()
    {
        using var temp = new TempDirectory();
        var target = Directory.CreateDirectory(WorkFolders.DefaultTarget(temp.Root)).FullName;
        var checker = new FolderChecker();

        Assert.Null(checker.Check(FolderRole.Target, target, temp.Root));
        Assert.Null(checker.Check(FolderRole.Source, temp.Root, target));
        Assert.Equal(FolderProblem.Overlapping, checker.Check(FolderRole.Source, target, temp.Root));
    }
}
