using NC.Blazor.Client.Authentication.Local;
using Xunit;

namespace NC.Tests.Authentication.Local;

public sealed class LocalEmailSourceTests
{
    [Theory]
    [InlineData("http://localhost:11337/api", "http://localhost:11337/api/local-emails")]
    [InlineData("http://app.localhost:11337/api/", "http://app.localhost:11337/api/local-emails")]
    [InlineData("http://127.0.0.1:11337/api", "http://127.0.0.1:11337/api/local-emails")]
    public void UrlFor_WhenDevelopmentOnLocalhost_ShouldNameTheHub(string apiUrl, string expected)
    {
        Assert.Equal(expected, LocalEmailSource.UrlFor("Development", apiUrl));
    }

    [Theory]
    [InlineData("Staging", "http://localhost:11337/api")]
    [InlineData("Production", "http://localhost:11337/api")]
    [InlineData("Development", "https://staging.example.test/api")]
    [InlineData("Development", "https://localhost.example.test/api")]
    [InlineData("Development", "http://192.168.1.20:11337/api")]
    [InlineData("Development", null)]
    public void UrlFor_WhenNotLocal_ShouldBeNull(string environment, string? apiUrl)
    {
        Assert.Null(LocalEmailSource.UrlFor(environment, apiUrl));
    }
}
