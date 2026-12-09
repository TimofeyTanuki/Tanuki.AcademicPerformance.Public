using System.Text.Json.Serialization;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;

[Serializable]
public sealed class Llm
{
    private bool enabled = false;
    private string baseUrl = string.Empty;
    private string? apiKey;
    private string model = string.Empty;
    private string systemPromptPath = "system_prompt.txt";
    private string? systemPrompt;
    private int timeoutSeconds = 60;
    private int? maxTokens = 768;
    private double? temperature = 0.7;

    [JsonPropertyName("Enabled")]
    public bool Enabled
    {
        get => enabled;
        set => enabled = value;
    }

    [JsonPropertyName("BaseUrl")]
    public string BaseUrl
    {
        get => baseUrl;
        set => baseUrl = value;
    }

    [JsonPropertyName("ApiKey")]
    public string? ApiKey
    {
        get => apiKey;
        set => apiKey = value;
    }

    [JsonPropertyName("Model")]
    public string Model
    {
        get => model;
        set => model = value;
    }

    [JsonPropertyName("SystemPromptPath")]
    public string SystemPromptPath
    {
        get => systemPromptPath;
        set => systemPromptPath = value;
    }

    [JsonPropertyName("SystemPrompt")]
    public string? SystemPrompt
    {
        get => systemPrompt;
        set => systemPrompt = value;
    }

    [JsonPropertyName("TimeoutSeconds")]
    public int TimeoutSeconds
    {
        get => timeoutSeconds;
        set => timeoutSeconds = value;
    }

    [JsonPropertyName("MaxTokens")]
    public int? MaxTokens
    {
        get => maxTokens;
        set => maxTokens = value;
    }

    [JsonPropertyName("Temperature")]
    public double? Temperature
    {
        get => temperature;
        set => temperature = value;
    }
}
