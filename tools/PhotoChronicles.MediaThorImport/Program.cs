using Microsoft.Data.Sqlite;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Data;
using PhotoChronicles.MediaThorImport;

// Moves the calendar of MediaThor v2 to PhotoChronicles and keeps full copies of old databases next to the new one.
// Usage: dotnet run --project tools/PhotoChronicles.MediaThorImport -- <v2 library.db> [other old database...] [--apply]
var isApplied = args.Contains("--apply");
var oldPaths = args.Where(argument => argument != "--apply").ToList();
if (oldPaths.Count == 0 || oldPaths.Any(path => !File.Exists(path)))
{
    Console.Error.WriteLine("Give the path of the MediaThor v2 database, then optionally other old databases.");
    return 1;
}

using var old = CalendarImporter.OpenReadOnly(oldPaths[0]);
var events = CalendarImporter.Read(old);
var entries = CalendarConverter.Convert(events);
foreach (var entry in entries)
{
    Console.WriteLine($"{entry.FirstDay:yyyy-MM-dd} {entry.LastDay:yyyy-MM-dd} | {EventNaming.DisplayName(entry.Location, entry.Title)} | {entry.Note}");
}

Console.WriteLine($"Old entries: {events.Count}, new events: {entries.Count}");
if (!isApplied)
{
    Console.WriteLine("Nothing was saved. Add --apply to save.");
    return 0;
}

var path = Path.GetFullPath(Database.ResolvePath());
var database = new Database(path);
database.Initialize();
var importer = new CalendarImporter(database);
if (await importer.HasImportedAsync())
{
    Console.Error.WriteLine("The calendar was already imported.");
    return 1;
}

var archive = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(path)!, "archive")).FullName;
Copy(path, Path.Combine(archive, "library-before-import.db"));
Copy(oldPaths[0], Path.Combine(archive, "mediathor-v2.db"));
foreach (var oldPath in oldPaths.Skip(1))
{
    Copy(oldPath, Path.Combine(archive, Path.GetFileName(oldPath)));
}

await importer.SaveAsync(entries);
Console.WriteLine($"Saved to {path}. Copies of old databases: {archive}");
return 0;

// The backup includes changes that are still in the WAL file, unlike a plain copy of the file.
static void Copy(string from, string to)
{
    if (File.Exists(to))
    {
        throw new IOException($"The copy already exists: {to}");
    }

    using var source = CalendarImporter.OpenReadOnly(from);
    using var target = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = to, Pooling = false }.ToString());
    target.Open();
    source.BackupDatabase(target);
}
