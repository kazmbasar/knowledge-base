using System.Text;
using System.Text.Json;
using KnowledgeBase.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure.AI;

public class OllamaEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;
    private readonly ILogger<OllamaEmbeddingService> _logger;

    public OllamaEmbeddingService(
        HttpClient httpClient,
        string model = "nomic-embed-text",
        ILogger<OllamaEmbeddingService>? logger = null)
    {
        _httpClient = httpClient;
        _model = model;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<OllamaEmbeddingService>.Instance;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new { model = _model, input = text };
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/embed", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(responseJson);
            
            var embeddings = doc.RootElement.GetProperty("embeddings");
            var firstEmbedding = embeddings[0];
            
            var result = new float[firstEmbedding.GetArrayLength()];
            var index = 0;
            foreach (var value in firstEmbedding.EnumerateArray())
            {
                result[index++] = value.GetSingle();
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate embedding for text");
            throw;
        }
    }

    public async Task<IEnumerable<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
    {
        var results = new List<float[]>();
        foreach (var text in texts)
        {
            var embedding = await GenerateEmbeddingAsync(text, cancellationToken);
            results.Add(embedding);
        }
        return results;
    }
}
