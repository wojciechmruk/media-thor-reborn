using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Tests.Folders;

public sealed class FolderBrowserTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly FolderBrowser _browser = new();

    [Fact]
    public void Open_Folder_ListsVisibleFoldersAndCountsMedia()
    {
        _temp.Write("b/x.jpg");
        _temp.Write("A/x.jpg");
        _temp.Write(".hidden/x.jpg");
        _temp.Write("@eaDir/x.jpg");
        _temp.Write("one.jpg");
        _temp.Write("two.MP4");
        _temp.Write("notes.txt");

        var listing = _browser.Open(_temp.Root + Path.DirectorySeparatorChar);

        Assert.Equal(["A", "b"], listing.Folders.Select(folder => folder.Name));
        Assert.Equal((_temp.Root, 2, true), (listing.Path, listing.MediaCount, listing.IsReadable));
        Assert.Equal(_temp.Root, listing.Trail[^1].Path);
        Assert.Equal(Path.GetPathRoot(_temp.Root), listing.Trail[0].Path);
    }

    [Fact]
    public void Open_MissingFolder_OpensTheClosestExistingOne() =>
        Assert.Equal(_temp.Root, _browser.Open(Path.Combine(_temp.Root, "gone", "deeper")).Path);

    [Theory]
    [InlineData("")]
    [InlineData("photos")]
    public void Open_NoFullPath_StartsAtHome(string path) =>
        Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), _browser.Open(path).Path);

    [Fact]
    public void GetShortcuts_AllExist() =>
        Assert.All(_browser.GetShortcuts(), link => Assert.True(Path.IsPathFullyQualified(link.Path)));

    public void Dispose() => _temp.Dispose();
}
