using PhotoChronicles.Core.Calendar;

namespace PhotoChronicles.Core.Tests.Calendar;

public sealed class FolderNameTests
{
    private static readonly string Root = Path.GetFullPath("/import/zdjecia");

    [Theory]
    [InlineData("wakacje_nad_morzem", "Wakacje nad morzem")]
    [InlineData("02 wakacje", "Wakacje")]
    [InlineData("Wakacje 2025", "Wakacje")]
    [InlineData("wakacje2025", "Wakacje")]
    [InlineData("2026-12 Malta", "Malta")]
    [InlineData("12.2026 Malta", "Malta")]
    [InlineData("08-03-2026 Basen", "Basen")]
    [InlineData("20260911 Kraków", "Kraków")]
    [InlineData("2025-07-28 BJJ", "BJJ")]
    [InlineData("18 urodziny Kasi", "18 urodziny Kasi")]
    [InlineData("Etap 2", "Etap 2")]
    [InlineData("Zdjęcia z wesela", "Zdjęcia z wesela")]
    [InlineData("Nowy Jork", "Nowy Jork")]
    [InlineData("Wesele - kopia (2)", "Wesele")]
    [InlineData("Hel", "Hel")]
    [InlineData("Pszczyna", "Pszczyna")]
    [InlineData("chrzciny", "Chrzciny")]
    [InlineData("Київ", "Київ")]
    [InlineData("2008-08_holandia", "Holandia")]
    [InlineData("2010-01-12-zima-i-my", "Zima i my")]
    [InlineData("2010-01-14-w-drodze-do-pracy", "W drodze do pracy")]
    public void Parse_MeaningfulName_IsRead(string folder, string expected) =>
        Assert.Equal(expected, FolderNameParser.Parse(folder).Name);

    [Theory]
    [InlineData("")]
    [InlineData("dfe")]
    [InlineData("sdfgh")]
    [InlineData("asdf")]
    [InlineData("aaaa")]
    [InlineData("a91f3c07")]
    [InlineData("02")]
    [InlineData("12345")]
    [InlineData("20260911")]
    [InlineData("2025-07-28")]
    [InlineData("20251003-17-13-55")]
    [InlineData("2025-10-03-02-copy")]
    [InlineData("DCIM")]
    [InlineData("100GOPRO")]
    [InlineData("101MSDCF")]
    [InlineData("Nowy folder (3)")]
    [InlineData("Zdjęcia z telefonu")]
    [InlineData("WhatsApp Images")]
    [InlineData("Telefon_2026-12")]
    [InlineData("07 lipiec")]
    [InlineData("_Originals")]
    [InlineData("2010_to_be_checked")]
    [InlineData("_do_ulozenia")]
    [InlineData("20200601_panorama1")]
    [InlineData("HERO11 Black 1")]
    [InlineData("100LGDSC1")]
    [InlineData("dzień 2")]
    [InlineData("część 1")]
    public void Parse_MeaninglessName_IsRejected(string folder) => Assert.Null(FolderNameParser.Parse(folder).Name);

    [Theory]
    [InlineData("wakacje/dfe/a.jpg", "Wakacje")]
    [InlineData("wakacje/2025-07-28/a.jpg", "Wakacje")]
    [InlineData("wakacje/Zolty_GoPro/a.jpg", "Wakacje")]
    [InlineData("wakacje/plaża/a.jpg", "Plaża")]
    [InlineData("02/a.jpg", null)]
    [InlineData("a.jpg", null)]
    public void Resolve_UsesTheClosestMeaningfulFolder(string file, string? expected) =>
        Assert.Equal(expected, Resolve(file)?.Name);

    [Fact]
    public void Resolve_FoldersAboveTheSource_AreIgnored() =>
        Assert.Null(new FolderNameResolver(
            Path.GetFullPath("/home/wakacje/02"), new Dictionary<string, string>(), [])
            .Resolve(Path.GetFullPath("/home/wakacje/02/a.jpg")));

    [Fact]
    public void Resolve_SourceItself_CanGiveTheName() =>
        Assert.Equal("Wakacje", new FolderNameResolver(
            Path.GetFullPath("/home/wakacje"), new Dictionary<string, string>(), [])
            .Resolve(Path.GetFullPath("/home/wakacje/02/a.jpg"))?.Name);

    [Fact]
    public void Resolve_ManualName_WinsAlsoWhenEmpty()
    {
        Assert.Equal(("Hel", true), Read(Resolve("wakacje/dfe/a.jpg", ("wakacje/dfe", "Hel"))));
        Assert.Equal(("", true), Read(Resolve("wakacje/a.jpg", ("wakacje", ""))));

        static (string?, bool?) Read(FolderLabel? label) => (label?.Name, label?.IsManual);
    }

    private static FolderLabel? Resolve(string file, params (string Folder, string Name)[] manual) =>
        new FolderNameResolver(
            Root, manual.ToDictionary(item => Path.Combine(Root, item.Folder), item => item.Name), ["Żółty GoPro"])
            .Resolve(Path.Combine(Root, file));
}
