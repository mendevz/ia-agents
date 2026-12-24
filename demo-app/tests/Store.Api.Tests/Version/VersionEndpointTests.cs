using Store.Api.Version;

namespace Store.Api.Tests.Version;

public class VersionEndpointTests
{
    [Fact]
    public void GetVersion_ReturnsAssemblyVersion()
    {
        var assembly = typeof(VersionEndpoint).Assembly;

        var response = VersionEndpoint.GetVersion(assembly);

        Assert.Equal(assembly.GetName().Version!.ToString(), response.Version);
        Assert.NotEmpty(response.Version);
    }
}
