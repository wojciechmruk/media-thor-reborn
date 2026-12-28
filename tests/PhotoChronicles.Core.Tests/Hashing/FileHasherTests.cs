using System.IO.Hashing;
using PhotoChronicles.Core.Hashing;

namespace PhotoChronicles.Core.Tests.Hashing;

public class FileHasherTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pc-hasher-tests-" + Guid.NewGuid().ToString("N"));

    public FileHasherTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public async Task HashFileAsync_XxHash64_MatchesOneShotHash()
    {
        var data = Enumerable.Range(0, 3_000_000).Select(i => (byte)(i * 31)).ToArray();
        var path = Path.Combine(_dir, "big.bin");
        await File.WriteAllBytesAsync(path, data);

        var result = await FileHasher.HashFileAsync(path, HashAlgorithmKind.XxHash64);

        Assert.Equal(Convert.ToHexStringLower(XxHash64.Hash(data)), result);
    }

    [Fact]
    public async Task HashFileAsync_XxHash128_MatchesOneShotHash()
    {
        var data = "zdjęcie rodzinne 2026-12-27"u8.ToArray();
        var path = Path.Combine(_dir, "small.jpg");
        await File.WriteAllBytesAsync(path, data);

        var result = await FileHasher.HashFileAsync(path, HashAlgorithmKind.XxHash128);

        Assert.Equal(Convert.ToHexStringLower(XxHash128.Hash(data)), result);
    }

    [Fact]
    public async Task HashFileAsync_IdenticalContent_DifferentName_ProducesSameHash()
    {
        var a = Path.Combine(_dir, "IMG_0001.jpg");
        var b = Path.Combine(_dir, "copy_of_wojtek.jpg");
        await File.WriteAllBytesAsync(a, [1, 2, 3, 4]);
        await File.WriteAllBytesAsync(b, [1, 2, 3, 4]);

        Assert.Equal(
            await FileHasher.HashFileAsync(a),
            await FileHasher.HashFileAsync(b));
    }

    [Fact]
    public async Task HashFileAsync_DifferentContent_ProducesDifferentHash()
    {
        var a = Path.Combine(_dir, "a.jpg");
        var b = Path.Combine(_dir, "b.jpg");
        await File.WriteAllBytesAsync(a, [1, 2, 3, 4]);
        await File.WriteAllBytesAsync(b, [1, 2, 3, 5]);

        Assert.NotEqual(
            await FileHasher.HashFileAsync(a),
            await FileHasher.HashFileAsync(b));
    }

    [Fact]
    public async Task HashFileAsync_EmptyFile_ReturnsHashOfEmptyInput()
    {
        var path = Path.Combine(_dir, "empty.mp4");
        await File.WriteAllBytesAsync(path, []);

        Assert.Equal(
            Convert.ToHexStringLower(XxHash64.Hash(ReadOnlySpan<byte>.Empty)),
            await FileHasher.HashFileAsync(path));
    }

    [Fact]
    public async Task HashFileAsync_MissingFile_Throws()
    {
        var path = Path.Combine(_dir, "nie-ma.jpg");

        await Assert.ThrowsAsync<FileNotFoundException>(() => FileHasher.HashFileAsync(path));
    }
}
