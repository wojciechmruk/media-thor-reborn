using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.UI.State;

public enum OperationMode
{
    Copy,
    Move,
}

/// <param name="Path">Empty when no folder is chosen.</param>
public sealed record FolderSelection(string Path, FolderProblem? Problem, IReadOnlyList<string> Recent)
{
    public static readonly FolderSelection Empty = new(string.Empty, null, []);

    public bool IsUsable => Path.Length > 0 && Problem is null;
}

/// <summary>Session settings: folders and operation mode. The top bar reads and writes this state.</summary>
public sealed class WorkspaceState(IFolderChecker checker, IRecentFolderRepository recentFolders)
{
    private readonly Dictionary<FolderRole, FolderSelection> _folders =
        Enum.GetValues<FolderRole>().ToDictionary(role => role, _ => FolderSelection.Empty);

    private Task? _loading;

    public OperationMode Mode { get; private set; } = OperationMode.Copy;

    /// <summary>True when both folders are chosen and can be used.</summary>
    public bool IsReady => _folders.Values.All(folder => folder.IsUsable);

    public event Action? Changed;

    public FolderSelection Folder(FolderRole role) => _folders[role];

    /// <summary>Restores the folders used last time. All callers wait for the same single load.</summary>
    public Task LoadAsync() => _loading ??= LoadRecentAsync();

    public async Task SetFolderAsync(FolderRole role, string? input)
    {
        var path = Clean(input);
        _folders[role] = _folders[role] with { Path = path, Problem = null };
        await CheckAllAsync();

        // The user may have chosen another folder while a slow disk was being checked.
        if (_folders[role].Path == path && _folders[role].IsUsable)
        {
            await recentFolders.AddAsync(role, path);
            _folders[role] = _folders[role] with { Recent = await recentFolders.GetAsync(role) };
            Changed?.Invoke();
        }
    }

    public void SetMode(OperationMode mode)
    {
        Mode = mode;
        Changed?.Invoke();
    }

    private async Task LoadRecentAsync()
    {
        foreach (var role in _folders.Keys)
        {
            var recent = await recentFolders.GetAsync(role);
            _folders[role] = new FolderSelection(recent.FirstOrDefault() ?? string.Empty, null, recent);
        }

        await CheckAllAsync();
    }

    // Both are checked, because changing one folder can create or remove an overlap with the other.
    private async Task CheckAllAsync()
    {
        foreach (var role in _folders.Keys)
        {
            var path = _folders[role].Path;
            var otherPath = _folders[Other(role)].Path;
            var problem = path.Length == 0 ? null : await Task.Run(() => checker.Check(role, path, otherPath));
            if (_folders[role].Path == path)
            {
                _folders[role] = _folders[role] with { Problem = problem };
            }
        }

        Changed?.Invoke();
    }

    private static FolderRole Other(FolderRole role) => role == FolderRole.Source ? FolderRole.Target : FolderRole.Source;

    // "Copy as path" in Windows adds quotes.
    private static string Clean(string? input)
    {
        var path = (input ?? string.Empty).Trim().Trim('"').Trim();
        return Path.IsPathFullyQualified(path) ? PathRules.Normalize(path) : path;
    }
}
