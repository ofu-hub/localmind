using System.Net.Http.Json;
using System.Text.Json;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Settings.Application;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Ollama;

public sealed class OllamaChatModel : IChatModel, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly IAiSettingsResolver _settingsResolver;
    private readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public OllamaChatModel(IOptions<OllamaOptions> options, IAiSettingsResolver settingsResolver)
    {
        _settingsResolver = settingsResolver;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(NormalizeBaseUrl(options.Value.BaseUrl), UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(Math.Max(30, options.Value.ChatRequestTimeoutSeconds))
        };
    }

    public async Task<ChatCompletionResult> GenerateAsync(ChatCompletionRequest request, CancellationToken cancellationToken)
    {
        var settings = await _settingsResolver.GetEffectiveAsync(cancellationToken);
        EnsureOllamaProvider(settings.ChatProvider, "chat");

        using var response = await _httpClient.PostAsJsonAsync(
            "api/chat",
            new OllamaChatRequest(
                settings.ChatModel,
                request.Messages.Select(message => new OllamaChatMessage(message.Role, message.Content)).ToArray(),
                false),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Ollama chat request failed with status {(int)response.StatusCode}: {body}");
        }

        var payload = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(_jsonSerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Ollama returned an empty chat payload.");

        if (payload.Message is null || string.IsNullOrWhiteSpace(payload.Message.Content))
        {
            throw new InvalidOperationException("Ollama returned an empty chat message.");
        }

        return new ChatCompletionResult(payload.Message.Content.Trim(), "ollama", payload.Model);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static void EnsureOllamaProvider(string provider, string usage)
    {
        if (!string.Equals(provider, "ollama", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Configured {usage} provider '{provider}' is not supported by the current runtime. Only 'ollama' is implemented.");
        }
    }

    private static string NormalizeBaseUrl(string baseUrl)
    {
        return baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/";
    }

    private sealed record OllamaChatRequest(string Model, IReadOnlyList<OllamaChatMessage> Messages, bool Stream);
    private sealed record OllamaChatMessage(string Role, string Content);
    private sealed record OllamaChatResponse(string Model, OllamaChatMessage? Message);
}
