using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Presentation;

public static class DeviceCategoryPresentation
{
    private static readonly IReadOnlyDictionary<DeviceCategory, string> Labels =
        new Dictionary<DeviceCategory, string>
        {
            [DeviceCategory.Phone] = "Telefon",
            [DeviceCategory.Camera] = "Aparat",
            [DeviceCategory.ActionCamera] = "GoPro",
            [DeviceCategory.Drone] = "Dron",
            [DeviceCategory.Messenger] = "Komunikator",
        };

    public static string Label(DeviceCategory category) => Labels[category];
}
