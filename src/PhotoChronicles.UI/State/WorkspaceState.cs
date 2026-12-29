namespace PhotoChronicles.UI.State;

public enum OperationMode
{
    Copy,
    Move,
}

/// <summary>Session settings: folders and operation mode. The top bar reads and writes this state.</summary>
public sealed class WorkspaceState
{
    public string SourcePath { get; private set; } = @"D:\Import\Telefon_2026-12";

    public string TargetPath { get; private set; } = @"E:\Rodzinne_Archiwum";

    public OperationMode Mode { get; private set; } = OperationMode.Copy;

    public event Action? Changed;

    public void SetSourcePath(string? path) => Update(() => SourcePath = path ?? string.Empty);

    public void SetTargetPath(string? path) => Update(() => TargetPath = path ?? string.Empty);

    public void SetMode(OperationMode mode) => Update(() => Mode = mode);

    private void Update(Action change)
    {
        change();
        Changed?.Invoke();
    }
}
