namespace PhotoChronicles.MediaThorImport;

/// <summary>A calendar entry of MediaThor v2. Almost all of them describe a single day.</summary>
public sealed record OldEvent(DateOnly FirstDay, DateOnly LastDay, string Name, string Location, string Description);
