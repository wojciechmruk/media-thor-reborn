using Microsoft.Extensions.DependencyInjection;
using Photino.Blazor;
using PhotoChronicles.Core;
using PhotoChronicles.Data;
using PhotoChronicles.Desktop;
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
    builder.Services.AddPhotoChroniclesCore().AddPhotoChroniclesData(Database.ResolvePath());
}

var app = builder.Build();

app.MainWindow
    .SetTitle("PhotoChronicles")
    .SetSize(1440, 900)
    .SetUseOsDefaultSize(false)
    .Center();

app.Run();
