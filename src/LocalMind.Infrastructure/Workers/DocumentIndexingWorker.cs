using LocalMind.Infrastructure.Options;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Workers;

public sealed class DocumentIndexingWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<IndexingWorkerOptions> options,
    ILogger<DocumentIndexingWorker> logger,
    TimeProvider timeProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromSeconds(Math.Max(options.Value.PollingIntervalSeconds, 1));
        using var timer = new PeriodicTimer(pollingInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessNextJobAsync(stoppingToken);
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    private async Task ProcessNextJobAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMind.Infrastructure.Persistence.LocalMindDbContext>();

        var indexingJob = await dbContext.IndexingJobs
            .OrderBy(indexingJob => indexingJob.CreatedAtUtc)
            .FirstOrDefaultAsync(indexingJob => indexingJob.Status == IndexingJobStatus.Pending, cancellationToken);

        if (indexingJob is null)
        {
            return;
        }

        var document = await dbContext.Documents.SingleAsync(doc => doc.Id == indexingJob.DocumentId, cancellationToken);
        var startedAtUtc = timeProvider.GetUtcNow();
        indexingJob.MarkProcessing(startedAtUtc);
        document.MarkProcessing(startedAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var delay = Math.Max(options.Value.SimulatedProcessingDelayMilliseconds, 0);
            if (delay > 0)
            {
                await Task.Delay(delay, cancellationToken);
            }

            var completedAtUtc = timeProvider.GetUtcNow();
            indexingJob.MarkCompleted(completedAtUtc);
            document.MarkAvailable(completedAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var failedAtUtc = timeProvider.GetUtcNow();
            indexingJob.MarkFailed("indexing-placeholder-failed", exception.Message, failedAtUtc);
            document.MarkFailed(exception.Message, failedAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogError(exception, "Failed to process indexing job {IndexingJobId} for document {DocumentId}.", indexingJob.Id, document.Id);
        }
    }
}
