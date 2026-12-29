using System.Reflection;

namespace Store.Api.Version;

public record VersionResponse(string Version);

public static class VersionEndpoint
{
    public static IEndpointRouteBuilder MapVersion(this IEndpointRouteBuilder app)
    {
        app.MapGet("/version", () => GetVersion(typeof(VersionEndpoint).Assembly))
            .WithName("GetVersion");
        return app;
    }

    public static VersionResponse GetVersion(Assembly assembly)
    {
        string version = assembly.GetName().Version?.ToString() ?? "unknown";
        return new VersionResponse(version);
    }
}
