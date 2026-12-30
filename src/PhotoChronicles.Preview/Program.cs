using PhotoChronicles.Core;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Preview.Components;
using PhotoChronicles.Data;
using PhotoChronicles.Geocoding;
using PhotoChronicles.Media;
using PhotoChronicles.UI;
using PhotoChronicles.UI.Localization;
using PhotoChronicles.UI.Sample;

// Browser preview of the UI (interactive server rendering). Does not replace the Photino host.
var builder = WebApplication.CreateBuilder(args);

// Without launchSettings the host starts as Production, where static files from the UI library (CSS)
// are not wired up by default when started with "dotnet run".
builder.WebHost.UseStaticWebAssets();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddPhotoChroniclesUi();
if (SampleData.IsRequested)
{
    builder.Services.AddSampleData();
}
else
{
    var databasePath = Database.ResolvePath();
    builder.Services
        .AddPhotoChroniclesCore()
        .AddPhotoChroniclesData(databasePath)
        .AddPhotoChroniclesGeocoding()
        .AddPhotoChroniclesMedia(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, "thumbnails"));
}

var app = builder.Build();
UiLanguage.Apply(await app.Services.GetRequiredService<ISettingsRepository>().GetLanguageAsync());

app.UseStaticFiles();
app.UseAntiforgery();
// Pages (@page) live in the UI library, so it must be added to routing explicitly.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(UiServiceCollectionExtensions).Assembly);

app.Run();
