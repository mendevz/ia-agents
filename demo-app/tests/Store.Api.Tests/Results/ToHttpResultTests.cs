using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Store.Api.Results;

namespace Store.Api.Tests.Results;

public class ToHttpResultTests
{
    [Fact]
    public void Success_ReturnsTheSuccessResultItWasGiven()
    {
        var expected = TypedResults.Ok("value");

        var actual = Result.Success("value").ToHttpResult(_ => expected);

        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task ConflictFailure_Returns409ProblemJsonWithTheErrorMessage()
    {
        var result = Result.Failure<string>(Error.Conflict("name.duplicate", "Name already exists."));
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await result.ToHttpResult(_ => TypedResults.Ok()).ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("Name already exists.", json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ValidationFailure_Returns400ValidationProblemWithTheErrorOnTheField()
    {
        var result = Result.Failure<string>(Error.Validation("categoryId", "products.category_not_found", "The category does not exist."));
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await result.ToHttpResult(_ => TypedResults.Ok()).ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("The category does not exist.", json.RootElement.GetProperty("errors").GetProperty("categoryId")[0].GetString());
    }
}
