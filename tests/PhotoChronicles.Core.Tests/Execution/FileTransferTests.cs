using PhotoChronicles.Core.Execution;
using PhotoChronicles.Core.Hashing;

namespace PhotoChronicles.Core.Tests.Execution;

public sealed class FileTransferTests : IDisposable
{
    // A disk in memory, separate from the temporary folder on most Linux systems.
    private const string OtherDisk = "/dev/shm";

    private readonly TempDirectory _temp = new();
    private readonly FileTransfer _transfer = new(new Sha256FileHasher());

    [Fact]
    public async Task Move_SameDisk_KeepsContentAndDate()
    {
        var from = _temp.Write("a/photo.jpg", 1, 2, 3);
        var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(from, date);
        var to = Path.Combine(_temp.Root, "b", "c", "photo.jpg");

        await _transfer.MoveAsync(from, to);

        AssertMoved(from, to, date);
    }

    [Fact]
    public async Task Move_OtherDisk_CopiesAndRemovesOriginal()
    {
        if (!Directory.Exists(OtherDisk))
        {
            return;
        }

        var folder = Path.Combine(OtherDisk, $"pc-tests-{Guid.NewGuid():N}");
        try
        {
            var from = _temp.Write("a/photo.jpg", 1, 2, 3);
            var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(from, date);
            var to = Path.Combine(folder, "photo.jpg");

            await _transfer.MoveAsync(from, to);

            AssertMoved(from, to, date);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task Move_TargetExists_ChangesNothing()
    {
        var from = _temp.Write("a/photo.jpg", 1);
        var to = _temp.Write("b/photo.jpg", 2);

        await Assert.ThrowsAsync<IOException>(() => _transfer.MoveAsync(from, to));

        Assert.Equal(((byte)1, (byte)2), (File.ReadAllBytes(from).Single(), File.ReadAllBytes(to).Single()));
    }

    public void Dispose() => _temp.Dispose();

    private static void AssertMoved(string from, string to, DateTime date)
    {
        Assert.False(File.Exists(from));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(to));
        Assert.Equal(date, File.GetLastWriteTimeUtc(to));
        Assert.Single(Directory.GetFileSystemEntries(Path.GetDirectoryName(to)!));
        Assert.Empty(Directory.GetFileSystemEntries(Path.GetDirectoryName(from)!));
    }
}
