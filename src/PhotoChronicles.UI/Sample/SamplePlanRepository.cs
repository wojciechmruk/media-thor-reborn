using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.UI.Sample;

/// <summary>Sample data from the mockup. Changes are not saved.</summary>
public sealed class SamplePlanRepository : IPlanRepository
{
    private static readonly DateTimeOffset Dec5 = new(2026, 12, 5, 10, 14, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Dec27 = new(2026, 12, 27, 9, 20, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<PlanItem> Items =
    [
        new(1, "IMG_20261205_101433.jpg", @"D:\Import\Telefon_2026-12\IMG_20261205_101433.jpg",
            MediaKind.Photo, 4_400_000, "a91f3c07", Dec5, DateSource.ExifOriginal,
            "Wojtek_Telefon", "SM-S918B", "Portlaoise · Zawody BJJ",
            "2026/12/2026-12-05_Portlaoise_Zawody_BJJ/", PlanStatus.Ok, true,
            new GeoPoint(53.0344, -7.2998), TimeSpan.Zero),

        new(2, "GX010231.MP4", @"D:\Import\Telefon_2026-12\GX010231.MP4",
            MediaKind.Video, 1_900_000_000, "5d02e911", Dec5.AddMinutes(48), DateSource.VideoCreated,
            "GoPro", "GoPro HERO11 Black", "Portlaoise · Zawody BJJ",
            "2026/12/2026-12-05_Portlaoise_Zawody_BJJ/", PlanStatus.Ok, true,
            null, TimeSpan.Zero),

        new(3, "DSC_0412.JPG", @"D:\Import\Telefon_2026-12\DSC_0412.JPG",
            MediaKind.Photo, 6_400_000, "c3b841aa", new DateTimeOffset(2026, 12, 27, 15, 40, 0, TimeSpan.Zero),
            DateSource.ExifOriginal, "Nikon_Stary", "NIKON D5100", "Malta / Gozo ?",
            "2026/12/2026-12-27_Malta_Gozo/", PlanStatus.MultipleLocationsInDay, true,
            new GeoPoint(36.0443, 14.2512), TimeSpan.FromHours(1)),

        new(4, "IMG_20261227_092011.jpg", @"D:\Import\Telefon_2026-12\IMG_20261227_092011.jpg",
            MediaKind.Photo, 4_100_000, "77e09b12", Dec27, DateSource.ExifOriginal,
            "Wojtek_Telefon", "SM-S918B", "Malta / Gozo ?",
            "2026/12/2026-12-27_Malta_Gozo/", PlanStatus.MultipleLocationsInDay, false,
            new GeoPoint(35.8989, 14.5146), TimeSpan.Zero),

        new(5, "IMG_20261205_101433(1).jpg", @"D:\Import\Telefon_2026-12\IMG_20261205_101433(1).jpg",
            MediaKind.Photo, 4_400_000, "a91f3c07", Dec5, DateSource.ExifOriginal,
            "Wojtek_Telefon", "SM-S918B", "Portlaoise · Zawody BJJ",
            string.Empty, PlanStatus.Duplicate, false,
            new GeoPoint(53.0344, -7.2998), TimeSpan.Zero),

        new(6, "IMG-20261205-WA0007.jpg", @"D:\Import\Telefon_2026-12\IMG-20261205-WA0007.jpg",
            MediaKind.Photo, 320_000, "0be4772d", Dec5, DateSource.FileName,
            "WhatsApp", "brak", "Portlaoise · Zawody BJJ",
            "2026/12/2026-12-05_…/IMG-…_dup.jpg", PlanStatus.Conflict, true,
            null, TimeSpan.Zero),

        new(7, "DJI_0057.MP4", @"D:\Import\Telefon_2026-12\DJI_0057.MP4",
            MediaKind.Video, 965_000_000, "19acd0f4", new DateTimeOffset(2026, 12, 22, 13, 5, 0, TimeSpan.Zero),
            DateSource.VideoCreated, "Dron", "DJI Mini 4 Pro", "Święta i Wyjazd",
            "2026/12/2026-12-20_24_Swieta_i_Wyjazd/", PlanStatus.Ok, true,
            new GeoPoint(52.4064, 16.9252), TimeSpan.Zero),

        new(8, "scan_0001.jpg", @"D:\Import\Telefon_2026-12\scan_0001.jpg",
            MediaKind.Photo, 2_500_000, "e5f10a3b", null, null,
            "nieznane", "brak", "—",
            "_To_Review/", PlanStatus.MissingDate, true,
            null, TimeSpan.Zero),
    ];

    public Task<IReadOnlyList<PlanItem>> GetPlanAsync(
        string sourceRoot, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items);

    public Task<IReadOnlyList<PlanInput>> GetInputsAsync(
        string sourceRoot, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PlanInput>>([]);

    public Task<IReadOnlySet<string>> GetArchivedHashesAsync(string targetRoot, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());

    public Task SaveAsync(IReadOnlyCollection<PlanDecision> decisions, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SetIncludedAsync(IReadOnlyCollection<long> fileIds, bool isIncluded, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SetPreferredAsync(long fileId, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<IReadOnlyList<DateCandidate>> GetDatesAsync(long fileId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DateCandidate>>(Items
            .Where(item => item.Id == fileId && item is { Date: not null, DateSource: not null })
            .Select(item => new DateCandidate(item.DateSource!.Value, item.Date!.Value.DateTime))
            .ToList());

    public Task SetDateAsync(long fileId, DateCandidate? date, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
