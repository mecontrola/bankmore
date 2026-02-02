using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace BankMore.Services.Transfer.API.HealthChecks;

/// <summary>
/// Health check for Redis connectivity.
/// Verifies that the Redis cache is available and responsive.
/// </summary>
/// <remarks>
/// Requirements: 11.2, 11.3 - Health check endpoint shall verify Redis connectivity
/// </remarks>
public class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<RedisHealthCheck> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RedisHealthCheck"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider to resolve Redis connection.</param>
    /// <param name="logger">The logger instance.</param>
    public RedisHealthCheck(
        IServiceProvider serviceProvider,
        ILogger<RedisHealthCheck> logger)
    {
        _redis = serviceProvider.GetService<IConnectionMultiplexer>();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        // If Redis is not configured, return degraded status
        if (_redis == null)
        {
            _logger.LogDebug("Redis health check: Redis not configured, returning degraded status");
            return HealthCheckResult.Degraded(
                "Redis is not configured. Using in-memory fallback.",
                data: new Dictionary<string, object>
                {
                    { "Configured", false }
                });
        }

        try
        {
            // Check if Redis is connected
            if (!_redis.IsConnected)
            {
                _logger.LogWarning("Redis health check failed: Not connected");
                return HealthCheckResult.Unhealthy(
                    "Redis is not connected.",
                    data: new Dictionary<string, object>
                    {
                        { "IsConnected", false }
                    });
            }

            // Perform a PING to verify connectivity
            var db = _redis.GetDatabase();
            var latency = await db.PingAsync();

            _logger.LogDebug("Redis health check passed. Latency: {Latency}ms", latency.TotalMilliseconds);

            return HealthCheckResult.Healthy(
                $"Redis connection is healthy. Latency: {latency.TotalMilliseconds:F2}ms",
                data: new Dictionary<string, object>
                {
                    { "IsConnected", true },
                    { "LatencyMs", latency.TotalMilliseconds }
                });
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis health check failed: Connection error");
            return HealthCheckResult.Unhealthy(
                "Redis connection error.",
                exception: ex,
                data: new Dictionary<string, object>
                {
                    { "Error", ex.Message }
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Redis health check failed with exception");
            return HealthCheckResult.Unhealthy(
                "Redis health check failed.",
                exception: ex,
                data: new Dictionary<string, object>
                {
                    { "Error", ex.Message }
                });
        }
    }
}
