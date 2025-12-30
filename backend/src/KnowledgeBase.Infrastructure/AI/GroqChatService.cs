using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace KnowledgeBase.Infrastructure.AI;

public class GroqChatService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;
    private readonly ILogger<GroqChatService> _logger;

    public GroqChatService(
        HttpClient httpClient,
        string model = "llama-3.3-70b-versatile",
        ILogger<GroqChatService>? logger = null)
    {
        _httpClient = httpClient;
        _model = model;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<GroqChatService>.Instance;
    }

    public async Task<string> GenerateResponseAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new
            {
                model = _model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userMessage }
                },
                temperature = 0.7,
                max_tokens = 2048
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/openai/v1/chat/completions", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(responseJson);
            
            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? string.Empty;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            _logger.LogError(ex, "Groq API authentication failed. Check your API key.");
            throw new Exception("Groq API authentication failed. Please check your API key.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate chat response from Groq");
            throw;
        }
    }
}
