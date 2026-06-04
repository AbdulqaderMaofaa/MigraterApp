using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class RetryHandler : DelegatingHandler
{
    private readonly int _maxRetries;
    private readonly TimeSpan _baseDelay;

    public RetryHandler(int maxRetries = 3, TimeSpan? baseDelay = null)
    {
        _maxRetries = Math.Max(1, maxRetries);
        _baseDelay = baseDelay ?? TimeSpan.FromSeconds(1);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var attempt = 0;
        for (; ; )
        {
            attempt++;
            try
            {
                var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!IsTransientStatusCode(response.StatusCode) || attempt >= _maxRetries)
                    return response;

                // dispose and retry
                response.Dispose();
            }
            catch (HttpRequestException) when (attempt < _maxRetries)
            {
                // swallow and retry
            }

            var delay = TimeSpan.FromMilliseconds(_baseDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
            try { await Task.Delay(delay, cancellationToken).ConfigureAwait(false); } catch (OperationCanceledException) { throw; }
        }
    }

    private static bool IsTransientStatusCode(HttpStatusCode code)
    {
        return code == HttpStatusCode.RequestTimeout // 408
               || (int)code >= 500; // 5xx
    }
}
