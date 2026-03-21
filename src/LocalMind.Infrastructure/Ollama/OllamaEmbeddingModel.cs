using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Settings.Application;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Ollama;

public sealed class OllamaEmbeddingModel : IEmbeddingModel, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly IAiSettingsResolver _settingsResolver;
    private readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public OllamaEmbeddingModel(IOptions<OllamaOptions> options, IAiSettingsResolver settingsResolver)
    {
        _settingsResolver = settingsResolver;
        var timeoutSeconds = Math.Max(options.Value.EmbeddingRequestTimeoutSeconds, 30);
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(NormalizeBaseUrl(options.Value.BaseUrl), UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(timeoutSeconds)
        };
    }

    public async Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count == 0)
        {
            return Array.Empty<float[]>();
        }

        var settings = await _settingsResolver.GetEffectiveAsync(cancellationToken);
        EnsureOllamaProvider(settings.EmbeddingProvider, "embedding");

        var normalizedInputs = inputs
            .Select(static input => string.IsNullOrWhiteSpace(input) ? throw new ArgumentException("Embedding input cannot be empty.") : input.Trim())
            .ToArray();

        using var response = await _httpClient.PostAsJsonAsync("api/embed", new OllamaEmbedRequest(settings.EmbeddingModel, normalizedInputs), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return await GenerateUsingLegacyEndpointAsync(settings.EmbeddingModel, normalizedInputs, cancellationToken);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        var payload = await response.Content.ReadFromJsonAsync<OllamaEmbedResponse>(_jsonSerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Ollama returned an empty embeddings payload.");

        if (payload.Embeddings is null || payload.Embeddings.Count != normalizedInputs.Length)
        {
            throw new InvalidOperationException("Ollama returned an unexpected number of embedding vectors.");
        }

        return payload.Embeddings.Select(static embedding => embedding.ToArray()).ToArray();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private async Task<IReadOnlyList<float[]>> GenerateUsingLegacyEndpointAsync(string model, string[] inputs, CancellationToken cancellationToken)
    {
        var results = new List<float[]>(inputs.Length);

        foreach (var input in inputs)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/embeddings", new OllamaLegacyEmbeddingRequest(model, input), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateExceptionAsync(response, cancellationToken);
            }

            var payload = await response.Content.ReadFromJsonAsync<OllamaLegacyEmbeddingResponse>(_jsonSerializerOptions, cancellationToken)
                ?? throw new InvalidOperationException("Ollama returned an empty legacy embeddings payload.");

            if (payload.Embedding is null || payload.Embedding.Count == 0)
            {
                throw new InvalidOperationException("Ollama returned an empty legacy embedding vector.");
            }

            results.Add(payload.Embedding.ToArray());
        }

        return results;
    }

    private static void EnsureOllamaProvider(string provider, string usage)
    {
        if (!string.Equals(provider, "ollama", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Configured {usage} provider '{provider}' is not supported by the current runtime. Only 'ollama' is implemented.");
        }
    }

    private static async Task<InvalidOperationException> CreateExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return new InvalidOperationException($"Ollama embedding request failed with status {(int)response.StatusCode}: {body}");
    }

    private static string NormalizeBaseUrl(string baseUrl)
    {
        return baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/";
    }

    private sealed record OllamaEmbedRequest(string Model, IReadOnlyList<string> Input);
    private sealed record OllamaEmbedResponse(IReadOnlyList<IReadOnlyList<float>> Embeddings);
    private sealed record OllamaLegacyEmbeddingRequest(string Model, string Prompt);
    private sealed record OllamaLegacyEmbeddingResponse(IReadOnlyList<float> Embedding);
}