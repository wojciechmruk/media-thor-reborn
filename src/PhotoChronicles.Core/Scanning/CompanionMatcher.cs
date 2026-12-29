namespace PhotoChronicles.Core.Scanning;

/// <summary>Finds the video each companion file belongs to: same folder, same name without extension.</summary>
public static class CompanionMatcher
{
    // GoPro names the low-resolution copy GL010231.LRV while the video is GX010231.MP4 or GH010231.MP4.
    private const string GoProProxyPrefix = "GL";
    private static readonly string[] GoProVideoPrefixes = ["GX", "GH"];

    /// <summary>Maps every companion path to its video path, or to null when there is no match.</summary>
    public static IReadOnlyDictionary<string, string?> Match(IReadOnlyCollection<DiscoveredFile> files)
    {
        var videos = files
            .Where(file => file.Kind == ScannedFileKind.Video)
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .GroupBy(file => Key(file.Path))
            .ToDictionary(group => group.Key, group => group.First().Path);

        return files
            .Where(file => file.Kind == ScannedFileKind.Companion)
            .ToDictionary(
                file => file.Path,
                file => CandidateKeys(file.Path).Select(videos.GetValueOrDefault).FirstOrDefault(video => video is not null),
                PathRules.Comparer);
    }

    private static IEnumerable<(string? Directory, string Name)> CandidateKeys(string companionPath)
    {
        var key = Key(companionPath);
        yield return key;

        if (key.Name.StartsWith(GoProProxyPrefix, StringComparison.Ordinal))
        {
            foreach (var prefix in GoProVideoPrefixes)
            {
                yield return key with { Name = prefix + key.Name[GoProProxyPrefix.Length..] };
            }
        }
    }

    private static (string? Directory, string Name) Key(string path) =>
        (Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path).ToUpperInvariant());
}
