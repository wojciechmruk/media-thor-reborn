using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.UI.Sample;

/// <summary>Mockup folders that do not exist on this disk, so every path is accepted and nothing is saved.</summary>
public sealed class SampleFolders : IFolderChecker, IRecentFolderRepository
{
    public FolderProblem? Check(FolderRole role, string path, string otherPath) => null;

    public Task<IReadOnlyList<string>> GetAsync(FolderRole role, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(
            [role == FolderRole.Source ? @"D:\Import\Telefon_2026-12" : @"E:\Rodzinne_Archiwum"]);

    public Task AddAsync(FolderRole role, string path, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
