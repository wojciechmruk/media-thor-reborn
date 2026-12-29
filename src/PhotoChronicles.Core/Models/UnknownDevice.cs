namespace PhotoChronicles.Core.Models;

/// <summary>A device without an alias, waiting to be named.</summary>
public sealed record UnknownDevice(string Make, string Model, int FileCount)
{
    public string RawName => string.Join(" · ", new[] { Make, Model }.Where(part => part.Length > 0));
}
