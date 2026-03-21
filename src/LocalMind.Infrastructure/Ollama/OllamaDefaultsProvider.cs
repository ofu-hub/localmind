using LocalMind.Infrastructure.Options;
using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings.Application;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Ollama;

public sealed class OllamaDefaultsProvider(IOptions<OllamaOptions> options) : IAiDefaultsProvider
{
    public AiSettingsSnapshot GetDefaults()
    {
        var configuration = options.Value;
        return new AiSettingsSnapshot("ollama", configuration.ChatModel, "ollama", configuration.EmbeddingModel);
    }
}
