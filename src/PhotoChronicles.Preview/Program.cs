using PhotoChronicles.Preview.Components;
using PhotoChronicles.UI;
using PhotoChronicles.UI.Localization;

// Browser preview of the UI (server-side rendering). Does not replace the Photino host.
UiLanguage.ApplyFromEnvironment();

var builder = WebApplication.CreateBuilder(args);

// Without launchSettings the host starts as Production, where static files from the UI library (CSS)
// are not wired up by default when started with "dotnet run".
builder.WebHost.UseStaticWebAssets();

builder.Services.AddRazorComponents();
builder.Services.AddPhotoChroniclesUi();

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();
// Pages (@page) live in the UI library, so it must be added to routing explicitly.
app.MapRazorComponents<App>()
    .AddAdditionalAssemblies(typeof(UiServiceCollectionExtensions).Assembly);

app.Run();
