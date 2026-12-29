namespace PhotoChronicles.Core.Scanning;

/// <summary>Decides which files are media and which folders and files are system noise.</summary>
public static class MediaFileRules
{
    private static readonly Dictionary<string, ScannedFileKind> KindByExtension = Build(
        (ScannedFileKind.Photo,
            ".jpg .jpeg .png .heic .heif .tif .tiff .bmp .gif .webp .dng .cr2 .cr3 .nef .arw .raf .orf .rw2"),
        (ScannedFileKind.Video, ".mp4 .mov .avi .mkv .wmv .m4v .mts .m2ts .3gp .mpg .mpeg .webm .360 .insv"),
        (ScannedFileKind.Companion, ".thm .lrv .lrf .srt .aac"));

    private static readonly HashSet<string> ExcludedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "$RECYCLE.BIN", "System Volume Information", "lost+found", "@eaDir", "#recycle",
    };

    /// <summary>Returns null for files that are not media.</summary>
    public static ScannedFileKind? Classify(string fileName) =>
        KindByExtension.TryGetValue(Path.GetExtension(fileName), out var kind) ? kind : null;

    /// <summary>Recycle bins, NAS thumbnails and macOS "._" metadata files.</summary>
    public static bool IsExcluded(string name) =>
        ExcludedNames.Contains(name)
        || name.StartsWith("._", StringComparison.Ordinal)
        || name.StartsWith(".Trash", StringComparison.Ordinal);

    private static Dictionary<string, ScannedFileKind> Build(params (ScannedFileKind Kind, string Extensions)[] groups) =>
        groups
            .SelectMany(group => group.Extensions.Split(' '), (group, extension) => (extension, group.Kind))
            .ToDictionary(pair => pair.extension, pair => pair.Kind, StringComparer.OrdinalIgnoreCase);
}
