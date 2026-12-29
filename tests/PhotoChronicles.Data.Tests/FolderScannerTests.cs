using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Hashing;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Data.Tests;

/// <summary>Scanner working on real files and a real database; only failures are simulated.</summary>
public sealed class FolderScannerTests : DatabaseTest
{
    private readonly string _root;
    private readonly SpyHasher _hasher = new();
    private readonly StubMetadataReader _metadata = new();

    public FolderScannerTests() => _root = Directory.CreateDirectory(Path.Combine(TempPath, "foto")).FullName;

    [Fact]
    public async Task Scan_NewFiles_StoresHashesDuplicatesAndCompanionLinks()
    {
        Write("a.jpg", 1);
        Write("copy/a.jpg", 1);
        Write("GX010231.MP4", 2);
        Write("GL010231.LRV", 3);

        var result = await ScanAsync();

        Assert.Equal((4, 4, 0, 0), (result.TotalFiles, result.HashedFiles, result.UnchangedFiles, result.ErrorFiles));
        Assert.Equal(2L, Scalar("SELECT count(*) FROM files WHERE file_name = 'a.jpg'"));
        Assert.Equal(1L, Scalar("SELECT count(DISTINCT sha256) FROM files WHERE file_name = 'a.jpg'"));
        Assert.Equal("GX010231.MP4", Scalar("""
            SELECT v.file_name FROM files c JOIN files v ON v.id = c.companion_of_id WHERE c.kind = 'companion'
            """));
        Assert.Equal("completed 4 4 0", Scalar("""
            SELECT status || ' ' || total_files || ' ' || scanned_files || ' ' || error_files FROM scans
            """));
    }

    [Fact]
    public async Task Scan_UnchangedFiles_AreNotHashedAgain()
    {
        Write("a.jpg", 1);
        await ScanAsync();
        _hasher.Paths.Clear();

        var result = await ScanAsync();

        Assert.Empty(_hasher.Paths);
        Assert.Equal(1, result.UnchangedFiles);
        Assert.Equal(1L, Scalar("SELECT count(*) FROM files"));
    }

    [Theory]
    [InlineData(1, "/target/a.jpg")]
    [InlineData(9, null)]
    public async Task Scan_ModifiedFile_ClearsDerivedDataOnlyWhenContentChanged(
        byte newContent, string? expectedTarget)
    {
        var path = Write("a.jpg", 1);
        await ScanAsync();
        Execute("UPDATE files SET target_path = '/target/a.jpg'");

        Write("a.jpg", newContent);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddHours(1));
        await ScanAsync();

        Assert.Equal((object?)expectedTarget ?? DBNull.Value, Scalar("SELECT target_path FROM files"));
    }

    [Fact]
    public async Task Scan_NewPhoto_StoresMetadata()
    {
        Write("a.jpg", 1);

        await ScanAsync();

        Assert.Equal("2025-07-28T09:16:43 exif_original 52.5 21.25 320 240 Xiaomi Phone", Scalar("""
            SELECT concat_ws(' ', date_best, date_best_source, latitude, longitude, width, height, device_make, device_model)
            FROM files
            """));
        Assert.Equal("exif_original 1, file_name 0", Scalar("""
            SELECT group_concat(source || ' ' || has_time, ', ') FROM (SELECT * FROM file_dates ORDER BY source)
            """));
    }

    [Fact]
    public async Task Scan_KnownFileWithoutMetadata_ReadsItWithoutHashing()
    {
        Write("a.jpg", 1);
        await ScanAsync();
        Execute("DELETE FROM file_dates; UPDATE files SET metadata_version = NULL, date_best = NULL, date_best_source = NULL");
        _hasher.Paths.Clear();

        var result = await ScanAsync();

        Assert.Empty(_hasher.Paths);
        Assert.Equal(1, result.UnchangedFiles);
        Assert.Equal("2025-07-28T09:16:43", Scalar("SELECT date_best FROM files"));
    }

    [Fact]
    public async Task Scan_UnchangedFilesAndCompanions_DoNotReadMetadata()
    {
        Write("a.jpg", 1);
        Write("a.thm", 2);

        await ScanAsync();
        await ScanAsync();

        Assert.Equal([Path.Combine(_root, "a.jpg")], _metadata.Paths);
    }

    [Fact]
    public async Task Scan_DateSetByUser_IsKept()
    {
        var path = Write("a.jpg", 1);
        await ScanAsync();
        Execute("UPDATE files SET date_best = '1999-05-05T00:00:00', date_is_manual = 1");

        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddHours(1));
        await ScanAsync();

        Assert.Equal(2, _metadata.Paths.Count);
        Assert.Equal("1999-05-05T00:00:00", Scalar("SELECT date_best FROM files"));
    }

    [Fact]
    public async Task Scan_UnreadableFile_IsRecordedAndRetriedNextTime()
    {
        Write("a.jpg", 1);
        Write("bad.jpg", 2);
        _hasher.BeforeHash = path =>
        {
            if (path.EndsWith("bad.jpg", StringComparison.Ordinal))
            {
                throw new IOException("Disk error");
            }
        };

        var first = await ScanAsync();
        Assert.Equal((1, 1), (first.HashedFiles, first.ErrorFiles));
        Assert.Equal("Disk error", Scalar("SELECT scan_error FROM files WHERE sha256 IS NULL"));

        _hasher.BeforeHash = null;
        var second = await ScanAsync();

        Assert.Equal((1, 0), (second.HashedFiles, second.ErrorFiles));
        Assert.Equal(0L, Scalar("SELECT count(*) FROM files WHERE sha256 IS NULL OR scan_error IS NOT NULL"));
    }

    [Fact]
    public async Task Scan_DeletedFile_BecomesMissing_AndReturnsToTheSameRow()
    {
        Write("a.jpg", 1);
        var path = Write("b.jpg", 2);
        await ScanAsync();

        File.Delete(path);
        Assert.Equal(1, (await ScanAsync()).MissingFiles);
        Assert.Equal("b.jpg", Scalar("SELECT file_name FROM files WHERE state = 'missing'"));

        Write("b.jpg", 2);
        await ScanAsync();
        Assert.Equal(2L, Scalar("SELECT count(*) FROM files WHERE state = 'present'"));
        Assert.Equal(2L, Scalar("SELECT count(*) FROM files"));
    }

    [Fact]
    public async Task Scan_EmptyFolder_DoesNotMarkEverythingMissing()
    {
        var path = Write("a.jpg", 1);
        await ScanAsync();
        File.Delete(path);

        Assert.Equal(0, (await ScanAsync()).MissingFiles);
        Assert.Equal("present", Scalar("SELECT state FROM files"));
    }

    [Fact]
    public async Task Scan_UnreadableFolder_KeepsItsFilesPresent()
    {
        Write("a.jpg", 1);
        var hidden = Write("locked/b.jpg", 2);
        await ScanAsync();
        var visible = new FileDiscovery().Discover(_root).Files.Where(file => file.Path != hidden).ToList();

        var result = await ScanAsync(new FixedDiscovery(new(visible, [], [Path.GetDirectoryName(hidden)!])));

        Assert.Equal(0, result.MissingFiles);
    }

    [Fact]
    public async Task Scan_SimilarlyNamedFolder_IsNotTouched()
    {
        Write("../foto2/x.jpg", 1);
        await ScanAsync(root: _root + "2");
        Write("a.jpg", 2);

        Assert.Equal(0, (await ScanAsync()).MissingFiles);
    }

    [Fact]
    public async Task Scan_Cancelled_KeepsFinishedFilesAndMarksNothingMissing()
    {
        var gone = Write("gone.jpg", 9);
        await ScanAsync();
        File.Delete(gone);
        Write("a.jpg", 1);
        Write("b.jpg", 2);
        _hasher.Paths.Clear();
        using var cancellation = new CancellationTokenSource();
        _hasher.BeforeHash = _ =>
        {
            if (_hasher.Paths.Count == 2)
            {
                cancellation.Cancel();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ScanAsync(cancellationToken: cancellation.Token));

        Assert.Equal(1L, Scalar("SELECT count(*) FROM files WHERE file_name IN ('a.jpg', 'b.jpg')"));
        Assert.Equal(0L, Scalar("SELECT count(*) FROM files WHERE state = 'missing'"));
        Assert.Equal("cancelled", Scalar("SELECT status FROM scans ORDER BY id DESC LIMIT 1"));
    }

    [Fact]
    public async Task Scan_UnexpectedError_MarksScanAsFailed()
    {
        Write("a.jpg", 1);
        _hasher.BeforeHash = _ => throw new InvalidOperationException();

        await Assert.ThrowsAsync<InvalidOperationException>(() => ScanAsync());

        Assert.Equal("failed", Scalar("SELECT status FROM scans"));
    }

    [Fact]
    public async Task Scan_MissingRoot_ThrowsWithoutRecordingScan()
    {
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => ScanAsync(root: Path.Combine(_root, "none")));

        Assert.Equal(0L, Scalar("SELECT count(*) FROM scans"));
    }

    private Task<ScanResult> ScanAsync(
        IFileDiscovery? discovery = null,
        string? root = null,
        CancellationToken cancellationToken = default) =>
        new FolderScanner(discovery ?? new FileDiscovery(), _hasher, _metadata, new SqliteScanRepository(Database))
            .ScanAsync(root ?? _root, cancellationToken: cancellationToken);

    private string Write(string relativePath, byte content)
    {
        var path = Path.GetFullPath(Path.Combine(_root, relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [content]);
        return path;
    }

    private sealed class SpyHasher : IFileHasher
    {
        private readonly Sha256FileHasher _inner = new();

        public List<string> Paths { get; } = [];

        public Action<string>? BeforeHash { get; set; }

        public Task<string> HashAsync(string path, CancellationToken cancellationToken = default)
        {
            Paths.Add(path);
            BeforeHash?.Invoke(path);
            return _inner.HashAsync(path, cancellationToken);
        }
    }

    private sealed class StubMetadataReader : IMetadataReader
    {
        private static readonly DateCandidate Taken = new(DateSource.ExifOriginal, new DateTime(2025, 7, 28, 9, 16, 43));

        public List<string> Paths { get; } = [];

        public MediaMetadata Read(DiscoveredFile file)
        {
            Paths.Add(file.Path);
            return new MediaMetadata(
                [Taken, new(DateSource.FileName, new DateTime(2025, 7, 28), HasTime: false)],
                Taken, new GeoPoint(52.5, 21.25), 320, 240, "Xiaomi", "Phone");
        }
    }

    private sealed class FixedDiscovery(DiscoveryResult result) : IFileDiscovery
    {
        public DiscoveryResult Discover(string root, CancellationToken cancellationToken = default) => result;
    }
}
