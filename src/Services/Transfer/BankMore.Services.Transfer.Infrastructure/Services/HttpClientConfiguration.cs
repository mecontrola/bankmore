using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Configuration for resilient HTTP client with Polly policies.
/// </summary>
/// <remarks>
/// Requirements: 9.1 - Implement retry with exponential backoff for transient failures
/// Requirements: 9.2 - Implement circuit breaker pattern to prevent cascade failures
/// Requirements: 9.3 - Implement timeout for all external HTTP calls
/// Requirements: 9.4 - Return appropriate error response when circuit breaker is open
/// </remarks>
public static class HttpClientConfiguration
{
    /// <summary>
    /// Adds a resilient HTTP client for the Current Account API with retry, circuit breaker, and timeout policies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The HTTP client builder for further configuration.</returns>
    public static IHttpClientBuilder AddResilientCurrentAccountClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var baseUrl = configuration["CurrentAccountApi:BaseUrl"] ?? "http://localhost:5001";

        return services.AddHttpClient<ICurrentAccountClient, CurrentAccountClient>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy())
        .AddPolicyHandler(GetTimeoutPolicy());
    }

    /// <summary>
    /// Creates a retry policy with exponential backoff for transient HTTP errors.
    /// Retries 3 times with delays of 2, 4, and 8 seconds.
    /// </summary>
    /// <remarks>
    /// Requirements: 9.1 - Implement retry with exponential backoff for transient failures
    /// </remarks>
    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TimeoutRejectedException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryAttempt, context) =>
                {
                    // Logging is handled by the caller
                });
    }

    /// <summary>
    /// Creates a circuit breaker policy that opens after 5 consecutive failures
    /// and stays open for 30 seconds before allowing a test request.
    /// </summary>
    /// <remarks>
    /// Requirements: 9.2 - Implement circuit breaker pattern to prevent cascade failures
    /// Requirements: 9.4 - Return appropriate error response when circuit breaker is open
    /// </remarks>
    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TimeoutRejectedException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, breakDelay) =>
                {
                    // Circuit breaker opened - logging handled by caller
                },
                onReset: () =>
                {
                    // Circuit breaker reset - logging handled by caller
                },
                onHalfOpen: () =>
                {
                    // Circuit breaker half-open - logging handled by caller
                });
    }

    /// <summary>
    /// Creates a timeout policy that cancels requests after 10 seconds.
    /// </summary>
    /// <remarks>
    /// Requirements: 9.3 - Implement timeout for all external HTTP calls
    /// </remarks>
    private static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy()
    {
        return Policy.TimeoutAsync<HttpResponseMessage>(
            timeout: TimeSpan.FromSeconds(10),
            timeoutStrategy: TimeoutStrategy.Optimistic);
    }
}
