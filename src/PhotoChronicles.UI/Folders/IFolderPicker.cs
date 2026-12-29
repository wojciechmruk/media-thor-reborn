namespace PhotoChronicles.UI.Folders;

/// <summary>System dialog for choosing a folder. Provided by the host, because a browser cannot return a disk path.</summary>
public interface IFolderPicker
{
    bool IsAvailable { get; }

    /// <summary>Returns the chosen path, or null when the user cancelled.</summary>
    Task<string?> PickAsync(string title, string initialPath);
}

/// <summary>Used by hosts without a system dialog; the built-in one is shown instead.</summary>
public sealed class NoFolderPicker : IFolderPicker
{
    public bool IsAvailable => false;

    public Task<string?> PickAsync(string title, string initialPath) => Task.FromResult<string?>(null);
}
