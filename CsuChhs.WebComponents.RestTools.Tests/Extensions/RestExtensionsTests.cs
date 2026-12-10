using CsuChhs.WebComponents.RestTools.Extensions;

namespace CsuChhs.WebComponents.RestTools.Tests.Extensions;

public class RestExtensionsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToProblemDetails_NullOrWhitespace_ReturnsNull(string? content)
    {
        Assert.Null(content.ToProblemDetails());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{ \"status\": ")]
    [InlineData("{ \"status\": \"abc\" }")]
    public void ToProblemDetails_InvalidJson_ReturnsNull(string content)
    {
        Assert.Null(content.ToProblemDetails());
    }

    [Fact]
    public void ToProblemDetails_FullPayload_MapsAllFields()
    {
        const string json = """
            {"status":400,"title":"Bad Request","detail":"Name is required","instance":"/widgets/1","type":"https://example.com/problems/validation"}
            """;

        var result = json.ToProblemDetails();

        Assert.NotNull(result);
        Assert.Equal(400, result.Status);
        Assert.Equal("Bad Request", result.Title);
        Assert.Equal("Name is required", result.Detail);
        Assert.Equal("/widgets/1", result.Instance);
        Assert.Equal("https://example.com/problems/validation", result.Type);
    }

    [Fact]
    public void ToProblemDetails_IsCaseInsensitive()
    {
        var result = """{"Status":404,"TITLE":"Not Found"}""".ToProblemDetails();

        Assert.NotNull(result);
        Assert.Equal(404, result.Status);
        Assert.Equal("Not Found", result.Title);
    }

    [Fact]
    public void ToProblemDetails_PartialPayload_LeavesOtherFieldsNull()
    {
        var result = """{"title":"Oops"}""".ToProblemDetails();

        Assert.NotNull(result);
        Assert.Equal("Oops", result.Title);
        Assert.Null(result.Status);
        Assert.Null(result.Detail);
    }

    [Fact]
    public void ToProblemDetails_UnknownProperties_AreIgnored()
    {
        var result = """{"status":500,"traceId":"abc","errors":{"x":["y"]}}""".ToProblemDetails();

        Assert.NotNull(result);
        Assert.Equal(500, result.Status);
    }

    [Fact]
    public void ToProblemDetails_JsonNullLiteral_ReturnsNull()
    {
        Assert.Null("null".ToProblemDetails());
    }
}
