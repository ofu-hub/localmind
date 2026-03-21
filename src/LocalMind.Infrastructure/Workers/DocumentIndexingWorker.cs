using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Workers;

public sealed class DocumentIndexingWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<IndexingWorkerOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromSeconds(Math.Max(options.Value.PollingIntervalSeconds, 1));
        using var timer = new PeriodicTimer(pollingInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
            await processor.ProcessNextPendingAsync(stoppingToken);

            if (!await timer.WaitForNextTickAsync(stoppingToken))
            {
                break;
            }
        }
    }
}