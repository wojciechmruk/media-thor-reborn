using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Presentation;

public static class DeviceCategoryPresentation
{
    public static string LabelKey(DeviceCategory category) => $"DeviceCategory_{category}";
}
