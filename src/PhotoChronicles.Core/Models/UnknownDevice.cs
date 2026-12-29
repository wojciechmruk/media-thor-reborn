namespace PhotoChronicles.Core.Models;

/// <summary>A device without an alias, waiting to be named.</summary>
public sealed record UnknownDevice(string RawName, int FileCount, string SuggestedAlias);
