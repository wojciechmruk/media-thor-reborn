using Microsoft.Extensions.DependencyInjection;
using Photino.Blazor;
using PhotoChronicles.Core;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Data;
using PhotoChronicles.Geocoding;
using PhotoChronicles.Media;
using PhotoChronicles.UI;
using PhotoChronicles.UI.Localization;
using PhotoChronicles.UI.Sample;

namespace PhotoChronicles.Desktop;

internal static class Program
{
    // The Windows web view works only on a single-threaded apartment thread.
    [STAThread]
    private static void Main(string[] args)
    {
        var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

        builder.RootComponents.Add<Routes>("#app");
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

        // Main cannot be async, because after "await" it would continue on another thread.
        UiLanguage.Apply(app.Services.GetRequiredService<ISettingsRepository>().GetLanguageAsync().GetAwaiter().GetResult());

        app.MainWindow
            .SetLogVerbosity(0)
            .SetTitle("MediaThor Reborn")
            .SetIconFile(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "icon.ico" : "icon.png"))
            .SetSize(1440, 900)
            .SetUseOsDefaultSize(false)
            .Center();

        app.Run();
    }
}
