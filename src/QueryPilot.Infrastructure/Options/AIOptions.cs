namespace QueryPilot.Infrastructure.Options;

/// <summary>Root "AI" section of appsettings.json - picks and configures the active provider.</summary>
public class AIOptions
{
    public const string SectionName = "AI";

    /// <summary>"Ollama", "OpenAI", "Groq", or "Gemini" (both free-tier-friendly). Case-insensitive.</summary>
    public string Provider { get; set; } = "Ollama";

    public OllamaOptions Ollama { get; set; } = new();

    public OpenAIOptions OpenAI { get; set; } = new();

    public GroqOptions Groq { get; set; } = new();

    public GeminiOptions Gemini { get; set; } = new();
}

public class GeminiOptions
{
    /// <summary>Free API key from https://aistudio.google.com/apikey.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>e.g. "gemini-1.5-flash" or "gemini-2.0-flash".</summary>
    public string Model { get; set; } = "gemini-1.5-flash";

    public double Temperature { get; set; } = 0.1;
}

public class GroqOptions
{
    /// <summary>Free API key from https://console.groq.com/keys.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>e.g. "llama-3.1-8b-instant" or "llama-3.3-70b-versatile".</summary>
    public string Model { get; set; } = "llama-3.1-8b-instant";

    public double Temperature { get; set; } = 0.1;
}

public class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>e.g. "llama3.2".</summary>
    public string Model { get; set; } = "llama3.2";

    public double Temperature { get; set; } = 0.1;

    public int TimeoutSeconds { get; set; } = 60;
}

public class OpenAIOptions
{
    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-4o-mini";

    public double Temperature { get; set; } = 0.1;
}
