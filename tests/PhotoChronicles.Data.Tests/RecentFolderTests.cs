using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Data.Tests;

public sealed class RecentFolderTests : DatabaseTest
{
    private SqliteRecentFolderRepository Repository => new(Database);

    [Fact]
    public async Task Add_KnownFolder_MovesItToTheTopWithoutRepeating()
    {
        await Repository.AddAsync(FolderRole.Source, "/a");
        await Repository.AddAsync(FolderRole.Source, "/b");
        await Repository.AddAsync(FolderRole.Target, "/archive");
        await Repository.AddAsync(FolderRole.Source, "/a");

        Assert.Equal(["/a", "/b"], await Repository.GetAsync(FolderRole.Source));
        Assert.Equal(["/archive"], await Repository.GetAsync(FolderRole.Target));
    }

    [Fact]
    public async Task Add_ManyFolders_KeepsTheNewestTen()
    {
        for (var number = 1; number <= 12; number++)
        {
            await Repository.AddAsync(FolderRole.Source, $"/{number}");
        }

        var recent = await Repository.GetAsync(FolderRole.Source);

        Assert.Equal(10, recent.Count);
        Assert.Equal(("/12", "/3"), (recent[0], recent[^1]));
    }
}
