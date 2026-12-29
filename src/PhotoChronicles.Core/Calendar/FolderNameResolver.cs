using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Calendar;

/// <param name="Folder">The source folder that gives the name.</param>
/// <param name="Name">Empty when the user wants no name for this folder.</param>
/// <param name="IsManual">Entered by the user, so it wins over the calendar.</param>
public sealed record FolderLabel(
    string Folder, string Name, bool IsManual, DateOnly? FirstDay = null, DateOnly? LastDay = null);

/// <summary>Names files after the closest source folder with a name entered by the user or a meaningful one.</summary>
/// <param name="sourceRoot">Folders above it are not considered.</param>
/// <param name="manualNames">Names entered by the user, by folder path.</param>
/// <param name="deviceAliases">Folders called like a device say nothing about the event.</param>
public sealed class FolderNameResolver(
    string sourceRoot,
    IReadOnlyDictionary<string, string> manualNames,
    IEnumerable<string> deviceAliases)
{
    private readonly Dictionary<string, FolderLabel?> _known = new(PathRules.Comparer);
    private readonly Dictionary<string, string> _manualNames = new(manualNames, PathRules.Comparer);
    private readonly HashSet<string> _devices =
        new(deviceAliases.Select(EventNaming.FolderText), StringComparer.OrdinalIgnoreCase);

    public FolderLabel? Resolve(string filePath) => ResolveFolder(Path.GetDirectoryName(filePath));

    private FolderLabel? ResolveFolder(string? folder)
    {
        if (string.IsNullOrEmpty(folder))
        {
            return null;
        }

        if (!_known.TryGetValue(folder, out var label))
        {
            label = Read(folder)
                ?? (PathRules.IsUnder(folder, sourceRoot) ? ResolveFolder(Path.GetDirectoryName(folder)) : null);
            _known[folder] = label;
        }

        return label;
    }

    private FolderLabel? Read(string folder)
    {
        if (_manualNames.TryGetValue(folder, out var manual))
        {
            return new FolderLabel(folder, manual, IsManual: true);
        }

        var parsed = FolderNameParser.Parse(Path.GetFileName(folder));
        return parsed.Name is { } name && !_devices.Contains(EventNaming.FolderText(name))
            ? new FolderLabel(folder, name, IsManual: false, parsed.FirstDay, parsed.LastDay)
            : null;
    }
}
