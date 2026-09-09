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
/// Groq's OpenAI-compatible Chat Completions API (https://console.groq.com). Recommended
/// provider for a free hosted demo: no cost, generous free-tier rate limits, and fast
/// inference on open models (e.g. llama-3.1-8b-instant) - unlike Ollama, it needs no
/// dedicated RAM/CPU on the host running the API.
/// </summary>
public class GroqService : IAIService
{
    private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";

    private readonly HttpClient _httpClient;
    private readonly GroqOptions _options;
    private readonly ILogger<GroqService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public GroqService(HttpClient httpClient, IOptions<AIOptions> options, ILogger<GroqService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value.Groq;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new AIServiceException("AI:Groq:ApiKey is not configured. Get a free key at https://console.groq.com/keys and set it via appsettings or the GROQ_API_KEY-backed AI__Groq__ApiKey environment variable.");
        }

        var payload = new
        {
            model = _options.Model,
            temperature = _options.Temperature,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Groq returned {StatusCode}: {Body}", response.StatusCode, body);
            throw new AIServiceException($"Groq request failed with status {(int)response.StatusCode}.");
        }

        var parsed = JsonSerializer.Deserialize<GroqChatResponse>(body, JsonOptions);
        var text = parsed?.Choices?.FirstOrDefault()?.Message?.Content;

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AIServiceException("Groq returned an empty completion.");
        }

        return text;
    }

    private class GroqChatResponse
    {
        [JsonPropertyName("choices")]
        public List<GroqChoice>? Choices { get; set; }
    }

    private class GroqChoice
    {
        [JsonPropertyName("message")]
        public GroqMessage? Message { get; set; }
    }

    private class GroqMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
