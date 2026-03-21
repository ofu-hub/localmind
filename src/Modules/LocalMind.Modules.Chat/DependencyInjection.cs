using LocalMind.Modules.Chat.Application;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.Modules.Chat;

public static class DependencyInjection
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<IChatService, ChatService>();
        return services;
    }
}
