using Microsoft.Extensions.DependencyInjection;
using Photino.Blazor;
using PhotoChronicles.Core;
using PhotoChronicles.Data;
using PhotoChronicles.Desktop;
using PhotoChronicles.Geocoding;
using PhotoChronicles.Media;
using PhotoChronicles.UI;
using PhotoChronicles.UI.Folders;
using PhotoChronicles.UI.Localization;
using PhotoChronicles.UI.Sample;

UiLanguage.ApplyFromEnvironment();

var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

builder.RootComponents.Add<Routes>("#app");
builder.Services.AddPhotoChroniclesUi().AddSingleton<IFolderPicker, PhotinoFolderPicker>();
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

app.MainWindow
    .SetLogVerbosity(0)
    .SetTitle("PhotoChronicles")
    .SetSize(1440, 900)
    .SetUseOsDefaultSize(false)
    .Center();

app.Run();
