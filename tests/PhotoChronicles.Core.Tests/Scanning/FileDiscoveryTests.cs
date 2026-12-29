using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Tests.Scanning;

public sealed class FileDiscoveryTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Discover_ReturnsMediaFromAllFolders_AndSkipsNoise()
    {
        _temp.Write("a.jpg", 1, 2, 3);
        _temp.Write("sub/deep/b.MP4");
        _temp.Write(".hidden/c.jpg");
        _temp.Write("notes.txt");
        _temp.Write("._a.jpg");
        _temp.Write("@eaDir/a.jpg");
        _temp.Write("$RECYCLE.BIN/x.jpg");

        var result = Discover();

        Assert.Equal(["a.jpg", "b.MP4", "c.jpg"], result.Files.Select(file => Path.GetFileName(file.Path)).Order());
        var photo = result.Files.Single(file => file.Path.EndsWith("a.jpg", StringComparison.Ordinal));
        Assert.Equal(3, photo.SizeBytes);
        Assert.Equal(File.GetLastWriteTimeUtc(photo.Path).Ticks, photo.LastWriteUtcTicks);
        Assert.Empty(result.UnreadableDirectories);
    }

    [Fact]
    public void Discover_DoesNotFollowLinks()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // Creating links needs elevated rights there.
        }

        var photo = _temp.Write("a.jpg");
        Directory.CreateSymbolicLink(Path.Combine(_temp.Root, "loop"), _temp.Root);
        File.CreateSymbolicLink(Path.Combine(_temp.Root, "link.jpg"), photo);

        Assert.Equal(photo, Assert.Single(Discover().Files).Path);
    }

    [Fact]
    public void Discover_UnreadableFolder_IsReportedAndTheRestIsReturned()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            return; // Permissions cannot be taken away this way.
        }

        _temp.Write("a.jpg");
        var locked = Path.GetDirectoryName(_temp.Write("locked/b.jpg"))!;
        File.SetUnixFileMode(locked, UnixFileMode.None);
        try
        {
            var result = Discover();

            Assert.Single(result.Files);
            Assert.Equal([locked], result.UnreadableDirectories);
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public void Discover_MissingRoot_Throws() =>
        Assert.Throws<DirectoryNotFoundException>(() => new FileDiscovery().Discover(Path.Combine(_temp.Root, "none")));

    private DiscoveryResult Discover() => new FileDiscovery().Discover(_temp.Root);
}
