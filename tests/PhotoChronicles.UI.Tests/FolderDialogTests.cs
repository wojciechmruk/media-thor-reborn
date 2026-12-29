using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PhotoChronicles.UI.Components;
using PhotoChronicles.UI.Sample;

namespace PhotoChronicles.UI.Tests;

public sealed class FolderDialogTests
{
    [Fact]
    public async Task Render_ShowsFoldersToChoose()
    {
        var root = Directory.CreateTempSubdirectory("pc-ui-tests-");
        root.CreateSubdirectory("Wakacje");
        try
        {
            await using var services = new ServiceCollection().AddPhotoChroniclesUi().AddSampleData().BuildServiceProvider();
            await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);

            var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<FolderDialog>(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(FolderDialog.Title)] = "Title",
                    [nameof(FolderDialog.InitialPath)] = root.FullName,
                    [nameof(FolderDialog.Recent)] = new[] { "/recent/photos" },
                }))).ToHtmlString());

            Assert.Contains("Wakacje", html);
            Assert.Contains(root.Name, html);
            Assert.Contains("title=\"/recent/photos\"", html);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
