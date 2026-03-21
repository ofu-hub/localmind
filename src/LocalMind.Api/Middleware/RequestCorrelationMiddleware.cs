using System.Diagnostics;

namespace LocalMind.Api.Middleware;

public sealed class RequestCorrelationMiddleware(RequestDelegate next, ILogger<RequestCorrelationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);
        context.TraceIdentifier = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        var stopwatch = Stopwatch.StartNew();
        using (logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            logger.LogInformation("HTTP {Method} {Path} started.", context.Request.Method, context.Request.Path);

            try
            {
                await next(context);
                stopwatch.Stop();
                logger.LogInformation(
                    "HTTP {Method} {Path} completed with status {StatusCode} in {ElapsedMilliseconds} ms.",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds);
            }
            catch (Exception exception)
            {
                stopwatch.Stop();
                logger.LogError(
                    exception,
                    "HTTP {Method} {Path} failed after {ElapsedMilliseconds} ms.",
                    context.Request.Method,
                    context.Request.Path,
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Correlation-Id", out var existing) && !string.IsNullOrWhiteSpace(existing))
        {
            return existing.ToString().Trim();
        }

        return Guid.NewGuid().ToString("N");
    }
}
