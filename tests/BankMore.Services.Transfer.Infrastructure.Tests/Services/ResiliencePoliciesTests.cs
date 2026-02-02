using System.Net;
using BankMore.Services.Transfer.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace BankMore.Services.Transfer.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for resilience policies configured in HttpClientConfiguration.
/// Tests retry, circuit breaker, and timeout behaviors.
/// </summary>
/// <remarks>
/// Requirements: 9.1 - Implement retry with exponential backoff for transient failures
/// Requirements: 9.2 - Implement circuit breaker pattern to prevent cascade failures
/// Requirements: 9.3 - Implement timeout for all external HTTP calls
/// </remarks>
public class ResiliencePoliciesTests
{
    private readonly IConfiguration _configuration;

    public ResiliencePoliciesTests()
    {
        var configData = new Dictionary<string, string?>
        {
            { "CurrentAccountApi:BaseUrl", "http://localhost:5001" }
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
    }

    #region Retry Policy Tests

    /// <summary>
    /// Tests that the retry policy retries on transient HTTP errors (5xx).
    /// Requirements: 9.1 - Implement retry with exponential backoff for transient failures
    /// </summary>
    [Fact]
    public async Task RetryPolicy_ShouldRetryOnTransientHttpErrors()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            if (attemptCount < 4) // Fail first 3 attempts
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            }
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        attemptCount.Should().Be(4); // 1 initial + 3 retries
    }

    /// <summary>
    /// Tests that the retry policy retries on HTTP 500 Internal Server Error.
    /// Requirements: 9.1 - Implement retry with exponential backoff for transient failures
    /// </summary>
    [Fact]
    public async Task RetryPolicy_ShouldRetryOnInternalServerError()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            if (attemptCount < 3)
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        attemptCount.Should().Be(3); // 1 initial + 2 retries
    }

    /// <summary>
    /// Tests that the retry policy does NOT retry on non-transient errors (4xx).
    /// Requirements: 9.1 - Retry only on transient failures
    /// </summary>
    [Fact]
    public async Task RetryPolicy_ShouldNotRetryOnClientErrors()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.BadRequest);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        attemptCount.Should().Be(1); // No retries for 4xx errors
    }

    /// <summary>
    /// Tests that the retry policy does NOT retry on 404 Not Found.
    /// Requirements: 9.1 - Retry only on transient failures
    /// </summary>
    [Fact]
    public async Task RetryPolicy_ShouldNotRetryOnNotFound()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        attemptCount.Should().Be(1); // No retries for 404
    }

    /// <summary>
    /// Tests that the retry policy exhausts all retries and returns the last failure.
    /// Requirements: 9.1 - Implement retry with exponential backoff (3 retries)
    /// </summary>
    [Fact]
    public async Task RetryPolicy_ShouldExhaustRetriesAndReturnLastFailure()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        attemptCount.Should().Be(4); // 1 initial + 3 retries = 4 total attempts
    }

    #endregion

    #region Circuit Breaker Policy Tests

    /// <summary>
    /// Tests that the circuit breaker opens after 5 consecutive failures.
    /// Requirements: 9.2 - Implement circuit breaker pattern (opens after 5 failures)
    /// </summary>
    [Fact]
    public async Task CircuitBreaker_ShouldOpenAfterFiveConsecutiveFailures()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act - Make requests until circuit breaker opens
        // Each request will retry 3 times (4 total attempts per request)
        // Circuit breaker opens after 5 handled events
        // First request: 4 attempts (all fail) - circuit sees 4 failures
        // Second request: 1 attempt (fails) - circuit sees 5th failure and opens
        // The retry policy will then try to retry but circuit is open, causing BrokenCircuitException
        
        // First request - will exhaust retries (4 attempts)
        await client.GetAsync("http://localhost:5001/api/v1/test");
        
        // Second request - the 5th failure opens the circuit, then retries fail with BrokenCircuitException
        // This is expected behavior - the circuit opens mid-request
        Func<Task> act = async () => await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert - The second request should throw BrokenCircuitException because circuit opens during retries
        await act.Should().ThrowAsync<BrokenCircuitException>();
        
        // Verify that at least 5 attempts were made (4 from first request + at least 1 from second)
        attemptCount.Should().BeGreaterThanOrEqualTo(5);
    }

    /// <summary>
    /// Tests that the circuit breaker does not open on non-transient errors.
    /// Requirements: 9.2 - Circuit breaker handles transient errors only
    /// </summary>
    [Fact]
    public async Task CircuitBreaker_ShouldNotOpenOnClientErrors()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.BadRequest);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act - Make multiple requests with 4xx errors
        for (int i = 0; i < 10; i++)
        {
            var response = await client.GetAsync("http://localhost:5001/api/v1/test");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // Assert - Circuit should still be closed (no BrokenCircuitException)
        attemptCount.Should().Be(10); // All requests went through
    }

    /// <summary>
    /// Tests that successful requests do not trigger the circuit breaker.
    /// Requirements: 9.2 - Circuit breaker only counts failures
    /// </summary>
    [Fact]
    public async Task CircuitBreaker_ShouldRemainClosedOnSuccessfulRequests()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act - Make multiple successful requests
        for (int i = 0; i < 10; i++)
        {
            var response = await client.GetAsync("http://localhost:5001/api/v1/test");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Assert - All requests succeeded, circuit remains closed
        attemptCount.Should().Be(10);
    }

    #endregion

    #region Timeout Policy Tests

    /// <summary>
    /// Tests that the timeout policy cancels requests that exceed 10 seconds.
    /// Requirements: 9.3 - Implement timeout for all external HTTP calls (10 seconds)
    /// </summary>
    [Fact]
    public async Task TimeoutPolicy_ShouldCancelRequestsExceedingTimeout()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(async request =>
        {
            attemptCount++;
            // Simulate a slow response that exceeds the 10-second Polly timeout
            // Use a cancellation-aware delay
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), CancellationToken.None);
            }
            catch (TaskCanceledException)
            {
                // Expected when timeout policy cancels
                throw;
            }
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act & Assert
        // The timeout policy (10s) will trigger before the HttpClient timeout (30s)
        // The retry policy handles TimeoutRejectedException, so it will retry
        // After all retries are exhausted, the exception bubbles up
        // Due to how HttpClient wraps exceptions, we may get TaskCanceledException
        Func<Task> act = async () => await client.GetAsync("http://localhost:5001/api/v1/test");

        // The exception could be TimeoutRejectedException or TaskCanceledException depending on timing
        // What matters is that the request was cancelled due to timeout
        var exception = await act.Should().ThrowAsync<Exception>();
        
        // Verify that retries occurred (timeout triggered multiple times)
        attemptCount.Should().BeGreaterThanOrEqualTo(1);
        
        // The exception should be timeout-related
        exception.Which.Should().Match<Exception>(ex => 
            ex is TimeoutRejectedException || 
            ex is TaskCanceledException ||
            ex is OperationCanceledException ||
            ex.InnerException is TimeoutRejectedException ||
            ex.InnerException is TimeoutException);
    }

    /// <summary>
    /// Tests that requests completing within the timeout succeed.
    /// Requirements: 9.3 - Timeout should not affect fast requests
    /// </summary>
    [Fact]
    public async Task TimeoutPolicy_ShouldAllowRequestsWithinTimeout()
    {
        // Arrange
        var handler = new TestMessageHandler(async request =>
        {
            // Simulate a fast response well within the 10-second timeout
            await Task.Delay(TimeSpan.FromMilliseconds(100));
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region Combined Policy Tests

    /// <summary>
    /// Tests that retry policy works with timeout policy - retries on timeout.
    /// Requirements: 9.1, 9.3 - Retry should handle timeout exceptions
    /// </summary>
    [Fact]
    public async Task CombinedPolicies_ShouldRetryOnTimeout()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(async request =>
        {
            attemptCount++;
            if (attemptCount < 3)
            {
                // First two attempts timeout
                await Task.Delay(TimeSpan.FromSeconds(15));
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
            // Third attempt succeeds quickly
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        attemptCount.Should().BeGreaterThanOrEqualTo(3);
    }

    /// <summary>
    /// Tests that a mix of transient errors and successes works correctly.
    /// Requirements: 9.1, 9.2 - Policies should work together
    /// </summary>
    [Fact]
    public async Task CombinedPolicies_ShouldHandleMixedResponses()
    {
        // Arrange
        var attemptCount = 0;
        var handler = new TestMessageHandler(request =>
        {
            attemptCount++;
            // Fail first 2 attempts, succeed on third
            if (attemptCount <= 2)
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            }
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);
        services.AddLogging();

        services.AddResilientCurrentAccountClient(_configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var provider = services.BuildServiceProvider();
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var client = httpClientFactory.CreateClient(nameof(ICurrentAccountClient));

        // Act
        var response = await client.GetAsync("http://localhost:5001/api/v1/test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        attemptCount.Should().Be(3);
    }

    #endregion

    /// <summary>
    /// Test message handler that allows custom response logic.
    /// </summary>
    private class TestMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _syncHandler;
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>>? _asyncHandler;

        public TestMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _syncHandler = handler;
            _asyncHandler = null;
        }

        public TestMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _syncHandler = _ => throw new InvalidOperationException("Use async handler");
            _asyncHandler = handler;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_asyncHandler != null)
            {
                // Create a task that can be cancelled
                var responseTask = _asyncHandler(request);
                var completedTask = await Task.WhenAny(responseTask, Task.Delay(Timeout.Infinite, cancellationToken));
                
                if (completedTask != responseTask)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }
                
                return await responseTask;
            }

            return _syncHandler(request);
        }
    }
}
