using System.Globalization;
using System.Text;

namespace PhotoChronicles.TestMedia;

/// <summary>Writes test files to "media" and the expected results to "expected.csv" next to it.</summary>
public static class TestMediaWriter
{
    public const string MediaFolder = "media";
    public const string ManifestName = "expected.csv";

    /// <exception cref="IOException">The target already contains files; nothing is overwritten.</exception>
    public static void WriteAll(string targetFolder, IReadOnlyList<TestMediaCase> cases)
    {
        if (Directory.Exists(targetFolder) && Directory.EnumerateFileSystemEntries(targetFolder).Any())
        {
            throw new IOException($"Output folder is not empty: {targetFolder}");
        }

        foreach (var testCase in cases)
        {
            Write(Path.Combine(targetFolder, MediaFolder), testCase);
        }

        File.WriteAllText(Path.Combine(targetFolder, ManifestName), BuildManifest(cases));
    }

    /// <summary>Writes one file with its modification date and returns the full path.</summary>
    public static string Write(string rootFolder, TestMediaCase testCase)
    {
        var path = Path.Combine([rootFolder, .. testCase.RelativePath.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var stream = new FileStream(path, FileMode.CreateNew))
        {
            stream.Write(testCase.Content);
        }

        File.SetLastWriteTime(path, testCase.FileDate);
        return path;
    }

    private static string BuildManifest(IReadOnlyList<TestMediaCase> cases)
    {
        var csv = new StringBuilder("path,expected_date,expected_source,latitude,longitude,make,model,description\n");
        foreach (var testCase in cases)
        {
            var expected = testCase.Expected;
            csv.AppendJoin(',', new[]
            {
                testCase.RelativePath,
                expected.Date.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                expected.Source,
                expected.Latitude?.ToString(CultureInfo.InvariantCulture),
                expected.Longitude?.ToString(CultureInfo.InvariantCulture),
                expected.Make,
                expected.Model,
                testCase.Description,
            }.Select(Quote)).Append('\n');
        }

        return csv.ToString();
    }

    private static string Quote(string? value) => $"\"{value?.Replace("\"", "\"\"")}\"";
}
