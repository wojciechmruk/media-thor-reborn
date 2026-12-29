using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Tests.Scanning;

public sealed class ScanningRulesTests
{
    [Theory]
    [InlineData("IMG_1.JPG", ScannedFileKind.Photo)]
    [InlineData("a.heic", ScannedFileKind.Photo)]
    [InlineData("GX010231.MP4", ScannedFileKind.Video)]
    [InlineData("GL010231.LRV", ScannedFileKind.Companion)]
    [InlineData("notes.txt", null)]
    [InlineData("README", null)]
    public void Classify_UsesExtensionIgnoringCase(string name, ScannedFileKind? expected) =>
        Assert.Equal(expected, MediaFileRules.Classify(name));

    [Theory]
    [InlineData("GX010231.THM", "GX010231.MP4", true)]
    [InlineData("GL010231.LRV", "GX010231.MP4", true)]
    [InlineData("GL010231.LRV", "GH010231.MP4", true)]
    [InlineData("gl010231.lrv", "GX010231.MP4", true)]
    [InlineData("DJI_0057.SRT", "DJI_0057.MP4", true)]
    [InlineData("GL010232.LRV", "GX010231.MP4", false)]
    [InlineData("GX010231.THM", "other/GX010231.MP4", false)]
    [InlineData("IMG_1.AAC", "IMG_1.JPG", false)]
    public void Match_PairsCompanionWithVideoFromTheSameFolder(string companion, string other, bool matches)
    {
        var result = CompanionMatcher.Match([File(companion), File(other)]);

        Assert.Equal(matches ? File(other).Path : null, result[File(companion).Path]);
    }

    [Theory]
    [InlineData("foto/a.jpg", true)]
    [InlineData("foto/sub/a.jpg", true)]
    [InlineData("foto2/a.jpg", false)]
    [InlineData("foto", false)]
    public void IsUnder_ComparesWholeFolderNames(string path, bool expected) =>
        Assert.Equal(expected, PathRules.IsUnder(Path.GetFullPath(path), Path.GetFullPath("foto")));

    private static DiscoveredFile File(string relativePath) =>
        new(Path.GetFullPath(Path.Combine("card", relativePath)), MediaFileRules.Classify(relativePath)!.Value, 1, 1);
}
