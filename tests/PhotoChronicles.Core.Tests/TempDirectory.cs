namespace PhotoChronicles.Core.Tests;

/// <summary>Temporary folder with helpers for creating files, removed after the test.</summary>
public sealed class TempDirectory : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("pc-core-tests-").FullName;

    public string Write(string relativePath, params byte[] content)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
