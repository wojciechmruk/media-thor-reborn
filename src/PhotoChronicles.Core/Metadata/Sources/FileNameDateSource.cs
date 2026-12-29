using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Metadata.Sources;

public sealed class FileNameDateSource : IDateSource
{
    public IEnumerable<DateCandidate> Find(MediaContent content)
    {
        if (DateText.Find(Path.GetFileNameWithoutExtension(content.File.Path)) is { } found)
        {
            yield return new DateCandidate(DateSource.FileName, found.Value, found.HasTime);
        }
    }
}
