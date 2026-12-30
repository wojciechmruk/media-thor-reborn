namespace PhotoChronicles.Core.Metadata.Video;

/// <summary>One track of an MP4 file: who wrote it, the format of its data and where the data is.</summary>
public sealed record Mp4Track(
    string Handler,
    string Format,
    byte[] Description,
    IReadOnlyList<long> ChunkOffsets,
    IReadOnlyList<int> SampleSizes)
{
    public bool IsGoPro => Handler.Contains("GoPro", StringComparison.Ordinal);
}
