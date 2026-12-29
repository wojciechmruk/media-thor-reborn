using System.Globalization;

namespace PhotoChronicles.Data;

/// <summary>A single schema step: file Migrations/NNNN_name.sql.</summary>
public sealed record Migration(int Version, string Name, string Sql)
{
    private const string Prefix = "Migrations/";

    public static IReadOnlyList<Migration> LoadEmbedded()
    {
        var assembly = typeof(Migration).Assembly;

        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .Select(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                var fileName = Path.GetFileNameWithoutExtension(name[Prefix.Length..]);
                var version = int.Parse(fileName.Split('_')[0], CultureInfo.InvariantCulture);
                return new Migration(version, fileName, reader.ReadToEnd());
            })
            .OrderBy(migration => migration.Version)
            .ToList();
    }
}
