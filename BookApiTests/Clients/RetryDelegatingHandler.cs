using System.Net;
using Microsoft.Extensions.Logging;
using BookApiTests.Configuration;

namespace BookApiTests.Clients;

public class RetryDelegatingHandler : DelegatingHandler
{
    private readonly ExecutionSettings _execution;
    private readonly ILogger _logger;

    public RetryDelegatingHandler(ExecutionSettings execution, ILogger<RetryDelegatingHandler> logger)
    {
        _execution = execution;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var attempt = 0;
        while (true)
        {
            attempt++;
            var response = await base.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode || attempt > _execution.RetryCount || !IsTransient(response.StatusCode))
            {
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogWarning("HTTP {Status} for {Method} {Uri}. Body: {Body}", response.StatusCode, request.Method, request.RequestUri, Truncate(body));
                }
                return response;
            }

            var delayMs = (int)Math.Min(2000, 500 * Math.Pow(2, attempt - 1));
            _logger.LogInformation("Transient {Status}. Retrying in {Delay} ms (attempt {Attempt}/{Max})", response.StatusCode, delayMs, attempt, _execution.RetryCount);
            await Task.Delay(delayMs, cancellationToken);
        }
    }

    private static bool IsTransient(HttpStatusCode status) => status == HttpStatusCode.TooManyRequests || status == HttpStatusCode.ServiceUnavailable;

    private static string Truncate(string body, int maxLen = 300)
    {
        if (string.IsNullOrEmpty(body) || body.Length <= maxLen) return body;
        return body[..maxLen] + "...";
    }
}

