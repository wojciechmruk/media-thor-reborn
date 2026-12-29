using Photino.Blazor;
using PhotoChronicles.UI;
using PhotoChronicles.UI.Localization;

UiLanguage.ApplyFromEnvironment();

var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

builder.RootComponents.Add<Routes>("#app");
builder.Services.AddPhotoChroniclesUi();

var app = builder.Build();

app.MainWindow
    .SetTitle("PhotoChronicles")
    .SetSize(1440, 900)
    .SetUseOsDefaultSize(false)
    .Center();

app.Run();
