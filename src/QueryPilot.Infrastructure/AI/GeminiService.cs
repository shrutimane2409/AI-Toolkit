using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.AI;

/// <summary>
/// Google's Gemini API (https://aistudio.google.com) - another genuinely free option for a
/// hosted deployment: a free API key from AI Studio, generous free-tier rate limits, no
/// server to run. Uses the generateContent REST endpoint directly (no SDK dependency,
/// consistent with how OllamaService/OpenAIService/GroqService are implemented).
/// </summary>
public class GeminiService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public GeminiService(HttpClient httpClient, IOptions<AIOptions> options, ILogger<GeminiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value.Gemini;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new AIServiceException("AI:Gemini:ApiKey is not configured. Get a free key at https://aistudio.google.com/apikey and set it via appsettings or the AI__Gemini__ApiKey environment variable.");
        }

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_options.Model}:generateContent?key={_options.ApiKey}";

        var payload = new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = userPrompt } } } },
            generationConfig = new { temperature = _options.Temperature }
        };

        using var content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(url, content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini returned {StatusCode}: {Body}", response.StatusCode, body);
            throw new AIServiceException($"Gemini request failed with status {(int)response.StatusCode}.");
        }

        var parsed = JsonSerializer.Deserialize<GeminiResponse>(body, JsonOptions);
        var text = parsed?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AIServiceException("Gemini returned an empty completion (it may have been blocked by safety filters - check the response's promptFeedback).");
        }

        return text;
    }

    private class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidate>? Candidates { get; set; }
    }

    private class GeminiCandidate
    {
        [JsonPropertyName("content")]
        public GeminiContent? Content { get; set; }
    }

    private class GeminiContent
    {
        [JsonPropertyName("parts")]
        public List<GeminiPart>? Parts { get; set; }
    }

    private class GeminiPart
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
