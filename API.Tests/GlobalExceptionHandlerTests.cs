using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace API.Tests;

public class GlobalExceptionHandlerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ServerError_DoesNotExposeExceptionMessage()
    {
        var response = await _client.GetAsync("/plays");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("database", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ServerError_ReturnsTraceIdToFindTheLog()
    {
        var response = await _client.GetAsync("/plays");
        var body = await response.Content.ReadAsStringAsync();

        using var problem = JsonDocument.Parse(body);
        Assert.False(string.IsNullOrWhiteSpace(problem.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvalidId_ExplainsTheProblemToTheClient()
    {
        var response = await _client.GetAsync("/plays/0");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("must be greater than 0", body);
    }
}
