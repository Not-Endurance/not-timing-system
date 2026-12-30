using NoTiming.Ui.Application.Configuration;

namespace NoTiming.Ui.Application.Tests.Configuration;

public sealed class LocalhostSettingsTests
{
    [Theory]
    [InlineData("Development", "localhostsettings.Development.json")]
    [InlineData("Staging", "localhostsettings.Staging.json")]
    [InlineData("Production", "localhostsettings.Production.json")]
    public void FileFor_WhenServedByTheDevServer_ShouldNameTheEnvironmentFile(string environment, string expected)
    {
        var file = LocalhostSettings.FileFor("http://localhost:5000/", environment);

        Assert.Equal(expected, file);
    }

    [Fact]
    public void FileFor_WhenServedByTheShellOnLocalhost_ShouldReturnNull()
    {
        var file = LocalhostSettings.FileFor("http://localhost:11337/ui/", "Production");

        Assert.Null(file);
    }

    [Fact]
    public void FileFor_WhenDeployed_ShouldReturnNull()
    {
        var file = LocalhostSettings.FileFor("https://nts.example.com/", "Production");

        Assert.Null(file);
    }

    [Fact]
    public void FileFor_WhenEnvironmentIsUnknown_ShouldReturnNull()
    {
        var file = LocalhostSettings.FileFor("http://localhost:5000/", "Testing");

        Assert.Null(file);
    }
}
