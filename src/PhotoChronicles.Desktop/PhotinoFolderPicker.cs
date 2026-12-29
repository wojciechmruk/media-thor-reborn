using Photino.NET;
using PhotoChronicles.UI.Folders;

namespace PhotoChronicles.Desktop;

public sealed class PhotinoFolderPicker(PhotinoWindow window) : IFolderPicker
{
    public bool IsAvailable => true;

    public async Task<string?> PickAsync(string title, string initialPath)
    {
        var start = Directory.Exists(initialPath)
            ? initialPath
            : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var chosen = await window.ShowOpenFolderAsync(title, start, multiSelect: false);
        return chosen?.FirstOrDefault(path => !string.IsNullOrEmpty(path));
    }
}
