using Polly;
using Polly.Retry;

namespace Migrix.Infrastructure.ApiIntegration;

public static class PollyRetryHandler
{
    public static AsyncRetryPolicy CreateRetryPolicy(int retryCount = 3)
    {
        return Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount,
                attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (exception, timeSpan, attempt, context) =>
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Retry {attempt} after {timeSpan.Seconds}s: {exception.Message}");
                });
    }
}
