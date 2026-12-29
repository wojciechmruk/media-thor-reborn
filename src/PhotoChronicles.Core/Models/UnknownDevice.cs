namespace PhotoChronicles.Core.Models;

/// <summary>Urządzenie bez aliasu, czeka na nadanie nazwy.</summary>
public sealed record UnknownDevice(string RawName, int FileCount, string SuggestedAlias);
