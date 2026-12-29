using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Metadata.Sources;

/// <summary>Uses the closest parent folder that has a date in its name.</summary>
public sealed class FolderNameDateSource : IDateSource
{
    public IEnumerable<DateCandidate> Find(MediaContent content)
    {
        for (var folder = Path.GetDirectoryName(content.File.Path); folder is not null; folder = Path.GetDirectoryName(folder))
        {
            if (DateText.Find(Path.GetFileName(folder)) is { } found)
            {
                yield return new DateCandidate(DateSource.FolderName, found.Value.Date, HasTime: false);
                yield break;
            }
        }
    }
}
