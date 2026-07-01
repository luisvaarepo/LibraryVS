using System.Net;
using System.Net.Http;
using System.Text;
using LibraryValsoft.Services;
using LibraryValsoft.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LibraryValsoft.Tests.Services;

public class OpenRouterRagSearchServiceTests
{
    [Fact]
    public async Task RankBooksAsync_ReturnsEmptySuccess_WhenQueryIsBlank()
    {
        using var httpClient = new HttpClient(new HttpMessageHandlerStub((_, _) => throw new InvalidOperationException("Should not call HTTP")));
        var service = CreateService(httpClient, new OpenRouterOptions { ApiKey = "k", EmbeddingModel = "m" });

        var result = await service.RankBooksAsync("   ", new List<BookRagDocument> { MakeDoc(1, "A") });

        Assert.True(result.Succeeded);
        Assert.Empty(result.RankedBookIds);
        Assert.Null(result.Warning);
    }

    [Fact]
    public async Task RankBooksAsync_ReturnsFailure_WhenSettingsMissing()
    {
        using var httpClient = new HttpClient(new HttpMessageHandlerStub((_, _) => throw new InvalidOperationException("Should not call HTTP")));
        var service = CreateService(httpClient, new OpenRouterOptions());

        var result = await service.RankBooksAsync("search", new List<BookRagDocument> { MakeDoc(1, "A") });

        Assert.False(result.Succeeded);
        Assert.Contains("missing", result.Warning, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RankBooksAsync_ReturnsRankedIds_OnValidEmbeddingResponse()
    {
        var responseJson = """
        {
          "data": [
            { "index": 0, "embedding": [1.0, 0.0] },
            { "index": 1, "embedding": [0.9, 0.1] },
            { "index": 2, "embedding": [0.1, 0.9] }
          ]
        }
        """;

        using var httpClient = new HttpClient(new HttpMessageHandlerStub((request, _) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Contains("embeddings", request.RequestUri?.ToString());
            return HttpMessageHandlerStub.Json(HttpStatusCode.OK, responseJson);
        }));

        var service = CreateService(httpClient, new OpenRouterOptions { ApiKey = "token", EmbeddingModel = "text-embedding" });

        var result = await service.RankBooksAsync("find", new List<BookRagDocument>
        {
            MakeDoc(10, "First"),
            MakeDoc(20, "Second")
        });

        Assert.True(result.Succeeded);
        Assert.Equal(new[] { 10, 20 }, result.RankedBookIds);
    }

    [Fact]
    public async Task RankBooksAsync_ReturnsFailure_WhenApiCallFails()
    {
        using var httpClient = new HttpClient(new HttpMessageHandlerStub((_, _) =>
            HttpMessageHandlerStub.Json(HttpStatusCode.BadRequest, "{\"error\":\"bad model\"}")));

        var service = CreateService(httpClient, new OpenRouterOptions { ApiKey = "token", EmbeddingModel = "bad" });

        var result = await service.RankBooksAsync("find", new List<BookRagDocument> { MakeDoc(1, "A") });

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Warning);
    }

    [Fact]
    public async Task RankBooksAsync_ReturnsFailure_WhenResponseVectorCountMismatchesInput()
    {
        var responseJson = """
        {
          "data": [
            { "index": 0, "embedding": [1.0, 0.0] }
          ]
        }
        """;

        using var httpClient = new HttpClient(new HttpMessageHandlerStub((_, _) => HttpMessageHandlerStub.Json(HttpStatusCode.OK, responseJson)));
        var service = CreateService(httpClient, new OpenRouterOptions { ApiKey = "token", EmbeddingModel = "text-embedding" });

        var result = await service.RankBooksAsync("find", new List<BookRagDocument> { MakeDoc(1, "A") });

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Warning);
        Assert.Empty(result.RankedBookIds);
    }

    [Fact]
    public async Task RankBooksAsync_ReturnsFallbackFailure_WhenHandlerThrows()
    {
        using var httpClient = new HttpClient(new HttpMessageHandlerStub((_, _) => throw new HttpRequestException("network down")));
        var service = CreateService(httpClient, new OpenRouterOptions { ApiKey = "token", EmbeddingModel = "text-embedding" });

        var result = await service.RankBooksAsync("find", new List<BookRagDocument> { MakeDoc(1, "A") });

        Assert.False(result.Succeeded);
        Assert.Contains("temporarily unavailable", result.Warning, StringComparison.OrdinalIgnoreCase);
    }

    private static OpenRouterRagSearchService CreateService(HttpClient client, OpenRouterOptions options)
    {
        return new OpenRouterRagSearchService(client, Options.Create(options), NullLogger<OpenRouterRagSearchService>.Instance);
    }

    private static BookRagDocument MakeDoc(int id, string title)
    {
        return new BookRagDocument
        {
            Id = id,
            Isbn = $"isbn-{id}",
            Title = title,
            Author = "Author",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }
}
