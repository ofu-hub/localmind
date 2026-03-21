using System.Net.Http.Json;
using System.Text.Json;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.AIProviders.Abstractions;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Ollama;

public sealed class OllamaChatModel : IChatModel, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _chatModel;
    private readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public OllamaChatModel(IOptions<OllamaOptions> options)
    {
        var configuration = options.Value;
        _chatModel = configuration.ChatModel;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(NormalizeBaseUrl(configuration.BaseUrl), UriKind.Absolute)
        };
    }

    public async Task<ChatCompletionResult> GenerateAsync(ChatCompletionRequest request, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/chat",
            new OllamaChatRequest(
                _chatModel,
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

    private static string NormalizeBaseUrl(string baseUrl)
    {
        return baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/";
    }

    private sealed record OllamaChatRequest(string Model, IReadOnlyList<OllamaChatMessage> Messages, bool Stream);
    private sealed record OllamaChatMessage(string Role, string Content);
    private sealed record OllamaChatResponse(string Model, OllamaChatMessage? Message);
}
