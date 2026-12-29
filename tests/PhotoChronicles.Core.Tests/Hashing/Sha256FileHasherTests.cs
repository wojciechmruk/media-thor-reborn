using System.Security.Cryptography;
using PhotoChronicles.Core.Hashing;

namespace PhotoChronicles.Core.Tests.Hashing;

public sealed class Sha256FileHasherTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly Sha256FileHasher _hasher = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task HashAsync_KnownContent_MatchesPublishedVector() =>
        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            await _hasher.HashAsync(_temp.Write("abc.jpg", "abc"u8.ToArray())));

    [Fact]
    public async Task HashAsync_EmptyFile_ReturnsHashOfEmptyInput() =>
        Assert.Equal(
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            await _hasher.HashAsync(_temp.Write("empty.mp4")));

    [Fact]
    public async Task HashAsync_FileLargerThanBuffer_HashesWholeContent()
    {
        var content = Enumerable.Range(0, 3_000_000).Select(i => (byte)(i * 31)).ToArray();

        Assert.Equal(
            Convert.ToHexStringLower(SHA256.HashData(content)),
            await _hasher.HashAsync(_temp.Write("big.mp4", content)));
    }

    [Fact]
    public async Task HashAsync_MissingFile_Throws() =>
        await Assert.ThrowsAsync<FileNotFoundException>(() => _hasher.HashAsync(Path.Combine(_temp.Root, "none.jpg")));
}
