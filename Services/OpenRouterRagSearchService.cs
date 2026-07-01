using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LibraryValsoft.Services;

/// <summary>
/// Configuration values needed to call OpenRouter APIs.
/// </summary>
public sealed class OpenRouterOptions
{
    /// <summary>
    /// API key used to authenticate requests to OpenRouter.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Optional chat model setting (not used by current embedding workflow).
    /// </summary>
    public string ChatModel { get; set; } = string.Empty;

    /// <summary>
    /// Embedding model name used to generate semantic vectors.
    /// </summary>
    public string EmbeddingModel { get; set; } = string.Empty;
}

/// <summary>
/// Lightweight book document sent for semantic ranking.
/// </summary>
public sealed class BookRagDocument
{
    public int Id { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Synopsis { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? Publisher { get; set; }
    public int? PublicationYear { get; set; }
    public string? Language { get; set; }
    public string? ShelfLocation { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>
/// Result object returned by semantic ranking, including warnings when fallback is used.
/// </summary>
public sealed class RagSearchResult
{
    /// <summary>
    /// Indicates whether semantic ranking completed successfully.
    /// </summary>
    public bool Succeeded { get; init; }

    /// <summary>
    /// Optional user-facing warning explaining why semantic ranking was unavailable.
    /// </summary>
    public string? Warning { get; init; }

    /// <summary>
    /// Ordered list of ranked book IDs from best semantic match to lowest.
    /// </summary>
    public List<int> RankedBookIds { get; init; } = new();
}

/// <summary>
/// Contract for services that rank books semantically from a natural-language query.
/// </summary>
public interface IBookRagSearchService
{
    /// <summary>
    /// Ranks candidate books by semantic similarity to the user's query.
    /// </summary>
    /// <param name="query">Natural-language search text entered by the user.</param>
    /// <param name="books">Candidate book documents eligible for ranking.</param>
    /// <param name="cancellationToken">Cancellation token propagated from the web request.</param>
    /// <returns>A ranking result with ordered IDs and optional warnings.</returns>
    Task<RagSearchResult> RankBooksAsync(string query, IReadOnlyList<BookRagDocument> books, CancellationToken cancellationToken = default);
}

/// <summary>
/// Calls OpenRouter embeddings API and uses cosine similarity to rank books semantically.
/// </summary>
public sealed class OpenRouterRagSearchService : IBookRagSearchService
{
    private const string OpenRouterEmbeddingsEndpoint = "https://openrouter.ai/api/v1/embeddings";

    private readonly HttpClient _httpClient;
    private readonly OpenRouterOptions _options;
    private readonly ILogger<OpenRouterRagSearchService> _logger;

    /// <summary>
    /// Creates the semantic search service.
    /// </summary>
    /// <param name="httpClient">HTTP client used to call OpenRouter API endpoints.</param>
    /// <param name="options">Application settings for OpenRouter authentication and model names.</param>
    /// <param name="logger">Logger used for operational diagnostics and warnings.</param>
    public OpenRouterRagSearchService(
        HttpClient httpClient,
        IOptions<OpenRouterOptions> options,
        ILogger<OpenRouterRagSearchService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RagSearchResult> RankBooksAsync(string query, IReadOnlyList<BookRagDocument> books, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query) || books.Count == 0)
        {
            return new RagSearchResult { Succeeded = true };
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.EmbeddingModel))
        {
            return new RagSearchResult
            {
                Succeeded = false,
                Warning = "Semantic search is unavailable because OpenRouter settings are missing."
            };
        }

        try
        {
            var inputs = new List<string>(books.Count + 1) { query.Trim() };
            inputs.AddRange(books.Select(BuildBookContent));

            var embeddingResponse = await GetEmbeddingsAsync(inputs, cancellationToken);
            if (!embeddingResponse.Succeeded)
            {
                return new RagSearchResult
                {
                    Succeeded = false,
                    Warning = embeddingResponse.Warning ?? "Semantic search could not rank results right now."
                };
            }

            var embeddings = embeddingResponse.Vectors;
            if (embeddings.Count != inputs.Count)
            {
                _logger.LogWarning("OpenRouter embeddings returned {Count} vectors for {Expected} inputs.", embeddings.Count, inputs.Count);
                return new RagSearchResult
                {
                    Succeeded = false,
                    Warning = "Semantic search could not rank results right now."
                };
            }

            var queryVector = embeddings[0];
            var rankedBookIds = books
                .Select((book, index) => new
                {
                    book.Id,
                    Score = CosineSimilarity(queryVector, embeddings[index + 1])
                })
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Id)
                .Select(x => x.Id)
                .ToList();

            return new RagSearchResult
            {
                Succeeded = true,
                RankedBookIds = rankedBookIds
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Semantic search via OpenRouter failed.");
            return new RagSearchResult
            {
                Succeeded = false,
                Warning = "Semantic search is temporarily unavailable. Showing regular results only."
            };
        }
    }

    /// <summary>
    /// Sends text inputs to OpenRouter and returns ordered embedding vectors.
    /// </summary>
    /// <param name="inputs">Input texts where index 0 is the query and remaining items are book documents.</param>
    /// <param name="cancellationToken">Cancellation token propagated from the web request.</param>
    /// <returns>An embedding response containing vectors or a warning when unavailable.</returns>
    private async Task<EmbeddingResponse> GetEmbeddingsAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        var payload = new
        {
            model = _options.EmbeddingModel,
            input = inputs
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, OpenRouterEmbeddingsEndpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Headers.TryAddWithoutValidation("HTTP-Referer", "https://localhost");
        request.Headers.TryAddWithoutValidation("X-Title", "LibraryVS");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("OpenRouter embeddings request failed: {StatusCode} {ReasonPhrase}. {Body}", (int)response.StatusCode, response.ReasonPhrase, responseBody);
            return new EmbeddingResponse
            {
                Succeeded = false,
                Warning = "Semantic search is unavailable. Configure OpenRouter:EmbeddingModel with an embeddings model (not a chat model)."
            };
        }

        using var json = JsonDocument.Parse(responseBody);
        if (!json.RootElement.TryGetProperty("data", out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
        {
            _logger.LogWarning("OpenRouter embeddings response did not contain a valid 'data' array. Response: {Body}", responseBody);
            return new EmbeddingResponse
            {
                Succeeded = false,
                Warning = "Semantic search is unavailable due to an invalid embeddings response."
            };
        }

        var orderedVectors = dataElement
            .EnumerateArray()
            .Select(item => new
            {
                Index = item.TryGetProperty("index", out var indexElement) && indexElement.ValueKind == JsonValueKind.Number
                    ? indexElement.GetInt32()
                    : -1,
                Vector = item.TryGetProperty("embedding", out var embeddingElement) && embeddingElement.ValueKind == JsonValueKind.Array
                    ? embeddingElement.EnumerateArray().Select(x => x.GetSingle()).ToArray()
                    : Array.Empty<float>()
            })
            .Where(x => x.Index >= 0 && x.Vector.Length > 0)
            .OrderBy(x => x.Index)
            .Select(x => x.Vector)
            .ToList();

        return new EmbeddingResponse
        {
            Succeeded = true,
            Vectors = orderedVectors
        };
    }

    /// <summary>
    /// Internal container for raw embedding call results.
    /// </summary>
    private sealed class EmbeddingResponse
    {
        /// <summary>
        /// Indicates whether embeddings were produced successfully.
        /// </summary>
        public bool Succeeded { get; init; }

        /// <summary>
        /// Optional warning message suitable for UI display.
        /// </summary>
        public string? Warning { get; init; }

        /// <summary>
        /// Ordered embedding vectors matching input order.
        /// </summary>
        public List<float[]> Vectors { get; init; } = new();
    }

    /// <summary>
    /// Converts a book into plain text fields so embedding models can understand it.
    /// </summary>
    /// <param name="book">Book document to convert into a semantic input string.</param>
    /// <returns>A normalized text block containing searchable book metadata.</returns>
    private static string BuildBookContent(BookRagDocument book)
    {
        return string.Join('\n',
            $"Id: {book.Id}",
            $"ISBN: {book.Isbn}",
            $"Title: {book.Title}",
            $"Author: {book.Author}",
            $"Synopsis: {book.Synopsis ?? string.Empty}",
            $"Description: {book.Description ?? string.Empty}",
            $"Category: {book.Category ?? string.Empty}",
            $"Publisher: {book.Publisher ?? string.Empty}",
            $"Publication Year: {(book.PublicationYear.HasValue ? book.PublicationYear.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)}",
            $"Language: {book.Language ?? string.Empty}",
            $"Shelf Location: {book.ShelfLocation ?? string.Empty}",
            $"Is Deleted: {book.IsDeleted}",
            $"Deleted At Utc: {(book.DeletedAtUtc.HasValue ? book.DeletedAtUtc.Value.ToString("O", CultureInfo.InvariantCulture) : string.Empty)}",
            $"Created At Utc: {book.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture)}",
            $"Updated At Utc: {book.UpdatedAtUtc.ToString("O", CultureInfo.InvariantCulture)}");
    }

    /// <summary>
    /// Calculates cosine similarity between two vectors to measure semantic closeness.
    /// </summary>
    /// <param name="left">First vector.</param>
    /// <param name="right">Second vector.</param>
    /// <returns>Similarity score in the range -1..1, or -1 when vectors are invalid.</returns>
    private static double CosineSimilarity(float[] left, float[] right)
    {
        if (left.Length == 0 || right.Length == 0 || left.Length != right.Length)
        {
            return -1d;
        }

        double dot = 0;
        double leftMagnitude = 0;
        double rightMagnitude = 0;

        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * right[i];
            leftMagnitude += left[i] * left[i];
            rightMagnitude += right[i] * right[i];
        }

        if (leftMagnitude == 0 || rightMagnitude == 0)
        {
            return -1d;
        }

        return dot / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude));
    }
}
