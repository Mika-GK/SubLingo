using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SubLingo.Services;

public sealed class TranslationService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly string _endpoint;
    private readonly string _apiKey;

    public TranslationService(string endpoint, string apiKey)
    {
        _endpoint = endpoint;
        _apiKey = apiKey;
    }

    public async Task<string> TranslateAsync(string text)
    {
        var payload = new TranslateRequest
        {
            Q = text,
            Source = "en",
            Target = "fa",
            Format = "text",
            ApiKey = string.IsNullOrWhiteSpace(_apiKey) ? null : _apiKey
        };

        using var response = await Http.PostAsJsonAsync(_endpoint, payload);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TranslateResponse>();
        return result?.TranslatedText?.Trim() ?? "";
    }

    private sealed class TranslateRequest
    {
        [JsonPropertyName("q")] public string Q { get; set; } = "";
        [JsonPropertyName("source")] public string Source { get; set; } = "en";
        [JsonPropertyName("target")] public string Target { get; set; } = "fa";
        [JsonPropertyName("format")] public string Format { get; set; } = "text";
        [JsonPropertyName("api_key")] [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ApiKey { get; set; }
    }

    private sealed class TranslateResponse
    {
        [JsonPropertyName("translatedText")] public string? TranslatedText { get; set; }
    }
}
