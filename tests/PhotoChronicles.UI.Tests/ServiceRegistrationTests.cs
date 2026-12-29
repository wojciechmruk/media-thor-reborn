using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.UI.Sample;

namespace PhotoChronicles.UI.Tests;

public sealed class ServiceRegistrationTests
{
    [Fact]
    public void AddSampleData_WithUi_ProvidesEverythingTheViewsNeed()
    {
        var services = new ServiceCollection().AddPhotoChroniclesUi().AddSampleData();

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(provider);
    }
}
