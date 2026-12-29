using PhotoChronicles.TestMedia;

if (args is not [var target])
{
    Console.Error.WriteLine("Usage: dotnet run --project tests/PhotoChronicles.TestMedia -- <empty output folder>");
    return 1;
}

try
{
    TestMediaWriter.WriteAll(target, TestMediaCatalog.All);
}
catch (IOException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

Console.WriteLine($"Created {TestMediaCatalog.All.Count} files in {Path.GetFullPath(target)}");
return 0;
