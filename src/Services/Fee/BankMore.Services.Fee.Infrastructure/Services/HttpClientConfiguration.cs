using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// Configuration for resilient HTTP clients using Polly.
/// </summary>
public static class HttpClientConfiguration
{
    /// <summary>
    /// Adds a resilient HTTP client for Current Account API with retry, circuit breaker, and timeout policies.
    /// </summary>
    public static IHttpClientBuilder AddResilientCurrentAccountClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddHttpClient<ICurrentAccountClient, CurrentAccountClient>(client =>
        {
            var baseUrl = configuration["CurrentAccountApi:BaseUrl"] ?? "http://localhost:5001";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy())
        .AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(3, retryAttempt =>
                TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
    }
}
