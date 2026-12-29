using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Abstractions;

/// <summary>One way of finding out when a file was made.</summary>
public interface IDateSource
{
    IEnumerable<DateCandidate> Find(MediaContent content);
}
