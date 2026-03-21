using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Workers;

public sealed class DocumentIndexingWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<IndexingWorkerOptions> options,
    ILogger<DocumentIndexingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromSeconds(Math.Max(options.Value.PollingIntervalSeconds, 1));
        using var timer = new PeriodicTimer(pollingInterval);

        logger.LogInformation("Document indexing worker started with polling interval {PollingIntervalSeconds} seconds.", pollingInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
            var processed = await processor.ProcessNextPendingAsync(stoppingToken);
            if (!processed)
            {
                logger.LogDebug("Document indexing worker found no pending jobs.");
            }

            if (!await timer.WaitForNextTickAsync(stoppingToken))
            {
                break;
            }
        }

        logger.LogInformation("Document indexing worker is stopping.");
    }
}
