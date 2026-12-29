using PhotoChronicles.Core.Devices;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Tests.Devices;

public sealed class DeviceSuggestionTests
{
    [Theory]
    [InlineData("GoPro", "HERO11 Black", "GoPro", DeviceCategory.ActionCamera)]
    [InlineData("DJI", "FC3411", "DJI", DeviceCategory.Drone)]
    [InlineData("samsung", "SM-S918B", "samsung", DeviceCategory.Phone)]
    [InlineData("NIKON CORPORATION", "NIKON D5100", "NIKON CORPORATION", DeviceCategory.Camera)]
    [InlineData("", "Scanner", "Scanner", DeviceCategory.Camera)]
    public void For_Maker_SuggestsAliasAndCategory(string make, string model, string alias, DeviceCategory category)
    {
        var suggestion = DeviceSuggestion.For(make, model);

        Assert.Equal((alias, category), (suggestion.Alias, suggestion.Category));
    }
}
