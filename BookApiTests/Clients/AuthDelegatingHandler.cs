using System.Net.Http.Headers;
using BookApiTests.Configuration;
using Microsoft.Extensions.Logging;

namespace BookApiTests.Clients;

public class AuthDelegatingHandler : DelegatingHandler
{
    private readonly IAuthClient _authClient;
    private readonly ILogger _logger;

    public AuthDelegatingHandler(IAuthClient authClient, ILogger<AuthDelegatingHandler> logger)
    {
        _authClient = authClient;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Attach bearer only if missing to avoid overriding any custom token
        if (request.Headers.Authorization is null)
        {
            await _authClient.AttachBearerAsync(request);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}

