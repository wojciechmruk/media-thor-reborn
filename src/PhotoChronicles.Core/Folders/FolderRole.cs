namespace PhotoChronicles.Core.Folders;

public enum FolderRole
{
    Source,
    Target,
}

/// <summary>Why a folder cannot be used.</summary>
public enum FolderProblem
{
    NotAbsolute,
    NotFound,
    NotReadable,
    NotWritable,

    /// <summary>Source and target are the same folder or one is inside the other.</summary>
    Overlapping,
}
