using System.Net;
using CsuChhs.WebComponents.Api.Exceptions;
using RestSharp;
using RestSharp.Authenticators;

namespace CsuChhs.WebComponents.RestTools.Tests;

public class JwtBaseClientTests
{
    private readonly JwtBaseClient _sut = new();

    #region InitializeRestClient

    [Fact]
    public void InitializeRestClient_WithoutToken_SetsBaseUrlAndNoAuthenticator()
    {
        using var client = _sut.InitializeRestClient("https://example.com/api");

        Assert.Equal(new Uri("https://example.com/api"), client.Options.BaseUrl);
        Assert.Null(client.Options.Authenticator);
    }

    [Fact]
    public void InitializeRestClient_WithToken_SetsJwtAuthenticator()
    {
        using var client = _sut.InitializeRestClient("https://example.com/api", "my-token");

        Assert.Equal(new Uri("https://example.com/api"), client.Options.BaseUrl);
        Assert.IsType<JwtAuthenticator>(client.Options.Authenticator);
    }

    [Fact]
    public async Task InitializeRestClient_WithToken_SendsBearerAuthorizationHeader()
    {
        using var listener = StartListener(out var prefix);
        var serverTask = RespondOnce(listener);

        using var client = _sut.InitializeRestClient(prefix, "abc.def.ghi");
        var response = await client.ExecuteAsync(new RestRequest("ping"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Bearer abc.def.ghi", await serverTask.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task InitializeRestClient_WithoutToken_SendsNoAuthorizationHeader()
    {
        using var listener = StartListener(out var prefix);
        var serverTask = RespondOnce(listener);

        using var client = _sut.InitializeRestClient(prefix);
        await client.ExecuteAsync(new RestRequest("ping"));

        Assert.Null(await serverTask.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    #endregion

    #region ErrorHandler (GET)

    [Fact]
    public void ErrorHandler_NotFound_ReturnsObjectNotFoundException()
    {
        var ex = _sut.ErrorHandler(HttpStatusCode.NotFound, "body", "widgets", null);

        Assert.IsType<ObjectNotFoundException>(ex);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Found)]
    public void ErrorHandler_UnauthorizedOrRedirect_ReturnsUnauthorizedAccessException(HttpStatusCode status)
    {
        var ex = _sut.ErrorHandler(status, "body", "widgets", null);

        Assert.IsType<UnauthorizedAccessException>(ex);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]
    public void ErrorHandler_OtherStatus_ReturnsFailedToFetchWithMessageAndInner(HttpStatusCode status)
    {
        var inner = new InvalidOperationException("inner");

        var ex = _sut.ErrorHandler(status, "trace", "widgets", inner);

        var fetch = Assert.IsType<FailedToFetchFromApiException>(ex);
        Assert.Equal("Failed to fetch widgets", fetch.Message);
        Assert.Same(inner, fetch.InnerException);
        Assert.False(fetch.Data.Contains("id"));
    }

    [Fact]
    public void ErrorHandler_WithId_AddsIdToData()
    {
        var ex = _sut.ErrorHandler(HttpStatusCode.InternalServerError, "trace", "widget", null, 42);

        var fetch = Assert.IsType<FailedToFetchFromApiException>(ex);
        Assert.Equal(42, fetch.Data["id"]);
    }

    [Fact]
    public void ErrorHandler_WithId_NotFound_ReturnsObjectNotFoundException()
    {
        var ex = _sut.ErrorHandler(HttpStatusCode.NotFound, null, "widget", null, 42);

        Assert.IsType<ObjectNotFoundException>(ex);
    }

    [Fact]
    public void ErrorHandler_NullResponseContent_DoesNotThrow()
    {
        var ex = Record.Exception(() => _sut.ErrorHandler(HttpStatusCode.InternalServerError, null, "widgets", null));

        Assert.Null(ex);
    }

    #endregion

    #region PostErrorHandler

    [Fact]
    public void PostErrorHandler_NotFound_ReturnsObjectNotFoundException()
    {
        Assert.IsType<ObjectNotFoundException>(
            _sut.PostErrorHandler(HttpStatusCode.NotFound, null, "widgets", null, null));
    }

    [Fact]
    public void PostErrorHandler_Unauthorized_ReturnsUnauthorizedAccessException()
    {
        Assert.IsType<UnauthorizedAccessException>(
            _sut.PostErrorHandler(HttpStatusCode.Unauthorized, null, "widgets", null, null));
    }

    [Fact]
    public void PostErrorHandler_OtherStatus_ReturnsFailedToSaveWithMessageAndInner()
    {
        var inner = new Exception("inner");

        var ex = _sut.PostErrorHandler(HttpStatusCode.BadRequest, "trace", "widgets", inner, new { Name = "x" });

        var save = Assert.IsType<FailedToSaveToApiException>(ex);
        Assert.Equal("Failed to create/update/delete widgets", save.Message);
        Assert.Same(inner, save.InnerException);
        Assert.False(save.Data.Contains("id"));
    }

    [Fact]
    public void PostErrorHandler_WithResourceModel_RecordsMoreDataThanWithout()
    {
        var withModel = _sut.PostErrorHandler(HttpStatusCode.BadRequest, "trace", "widgets", null, new { Name = "x" });
        var withoutModel = _sut.PostErrorHandler(HttpStatusCode.BadRequest, "trace", "widgets", null, null);

        Assert.True(withModel.Data.Count > withoutModel.Data.Count);
    }

    #endregion

    #region PutErrorHandler

    [Fact]
    public void PutErrorHandler_NotFound_ReturnsObjectNotFoundException()
    {
        Assert.IsType<ObjectNotFoundException>(
            _sut.PutErrorHandler(HttpStatusCode.NotFound, null, "widgets", null, null, 1));
    }

    [Fact]
    public void PutErrorHandler_Found_ReturnsUnauthorizedAccessException()
    {
        Assert.IsType<UnauthorizedAccessException>(
            _sut.PutErrorHandler(HttpStatusCode.Found, null, "widgets", null, null, 1));
    }

    [Fact]
    public void PutErrorHandler_OtherStatus_ReturnsFailedToSaveWithId()
    {
        var ex = _sut.PutErrorHandler(HttpStatusCode.InternalServerError, "trace", "widgets", null, new { A = 1 }, 7);

        var save = Assert.IsType<FailedToSaveToApiException>(ex);
        Assert.Equal("Failed to create/update/delete widgets", save.Message);
        Assert.Equal(7, save.Data["id"]);
    }

    #endregion

    #region DeleteErrorHandler

    [Fact]
    public void DeleteErrorHandler_NotFound_ReturnsObjectNotFoundException()
    {
        Assert.IsType<ObjectNotFoundException>(
            _sut.DeleteErrorHandler(HttpStatusCode.NotFound, null, "widgets", null, 1));
    }

    [Fact]
    public void DeleteErrorHandler_Unauthorized_ReturnsUnauthorizedAccessException()
    {
        Assert.IsType<UnauthorizedAccessException>(
            _sut.DeleteErrorHandler(HttpStatusCode.Unauthorized, null, "widgets", null, 1));
    }

    [Fact]
    public void DeleteErrorHandler_OtherStatus_ReturnsFailedToSaveWithId()
    {
        var inner = new Exception("inner");

        var ex = _sut.DeleteErrorHandler(HttpStatusCode.Conflict, "trace", "widgets", inner, 99);

        var save = Assert.IsType<FailedToSaveToApiException>(ex);
        Assert.Same(inner, save.InnerException);
        Assert.Equal(99, save.Data["id"]);
    }

    #endregion

    private static HttpListener StartListener(out string prefix)
    {
        var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();

        prefix = $"http://localhost:{port}/";
        var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();
        return listener;
    }

    /// <summary>Handles a single request and returns the Authorization header it received.</summary>
    private static Task<string?> RespondOnce(HttpListener listener) => Task.Run(async () =>
    {
        var ctx = await listener.GetContextAsync();
        var header = ctx.Request.Headers["Authorization"];
        ctx.Response.StatusCode = 200;
        ctx.Response.Close();
        return header;
    });
}
