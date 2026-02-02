using System.Text.Json;
using BankMore.Shared.Application.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Redis-based implementation of the idempotency service.
/// Stores response data with 24-hour TTL to ensure idempotent behavior.
/// </summary>
/// <remarks>
/// Requirements: 6.3 - Cache response with idempotency key for 24 hours
/// Requirements: 6.5 - Use Redis for distributed caching of idempotency records
/// </remarks>
public class RedisIdempotencyService : IIdempotencyService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisIdempotencyService> _logger;
    private readonly RedisIdempotencySettings _settings;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Default key prefix for idempotency entries in Redis.
    /// </summary>
    public const string DefaultKeyPrefix = "idempotency:";

    /// <summary>
    /// Default expiration time for idempotency entries (24 hours).
    /// </summary>
    public static readonly TimeSpan DefaultExpiration = TimeSpan.FromHours(24);

    /// <summary>
    /// Initializes a new instance of the RedisIdempotencyService.
    /// </summary>
    /// <param name="redis">The Redis connection multiplexer.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="settings">The Redis idempotency settings.</param>
    public RedisIdempotencyService(
        IConnectionMultiplexer redis,
        ILogger<RedisIdempotencyService> logger,
        IOptions<RedisIdempotencySettings> settings)
    {
        ArgumentNullException.ThrowIfNull(redis);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(settings?.Value);

        _redis = redis;
        _logger = logger;
        _settings = settings.Value;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    /// <summary>
    /// Initializes a new instance of the RedisIdempotencyService with direct settings (for testing).
    /// </summary>
    /// <param name="redis">The Redis connection multiplexer.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="settings">The Redis idempotency settings.</param>
    public RedisIdempotencyService(
        IConnectionMultiplexer redis,
        ILogger<RedisIdempotencyService> logger,
        RedisIdempotencySettings settings)
    {
        ArgumentNullException.ThrowIfNull(redis);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(settings);

        _redis = redis;
        _logger = logger;
        _settings = settings;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    /// <inheritdoc />
    public async Task<IdempotencyResult?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            _logger.LogWarning("Attempted to get idempotency result with null or empty key");
            return null;
        }

        try
        {
            var db = _redis.GetDatabase(_settings.DatabaseIndex);
            var redisKey = BuildRedisKey(key);

            var value = await db.StringGetAsync(redisKey);

            if (value.IsNullOrEmpty)
            {
                _logger.LogDebug("Idempotency key {Key} not found in cache", key);
                return null;
            }

            var result = JsonSerializer.Deserialize<IdempotencyResult>(value!, _jsonOptions);

            if (result != null)
            {
                _logger.LogDebug(
                    "Retrieved cached response for idempotency key {Key}, StatusCode: {StatusCode}, Timestamp: {Timestamp}",
                    key, result.StatusCode, result.Timestamp);
            }

            return result;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection error while getting idempotency key {Key}", key);
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize cached response for idempotency key {Key}", key);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, string responseBody, int statusCode, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Idempotency key cannot be null or empty.", nameof(key));
        }

        ArgumentNullException.ThrowIfNull(responseBody);

        if (statusCode < 100 || statusCode > 599)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode), "Status code must be between 100 and 599.");
        }

        if (expiration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(expiration), "Expiration must be a positive time span.");
        }

        try
        {
            var db = _redis.GetDatabase(_settings.DatabaseIndex);
            var redisKey = BuildRedisKey(key);

            var result = new IdempotencyResult
            {
                ResponseBody = responseBody,
                StatusCode = statusCode,
                Timestamp = DateTime.UtcNow
            };

            var serialized = JsonSerializer.Serialize(result, _jsonOptions);

            var success = await db.StringSetAsync(redisKey, serialized, expiration);

            if (success)
            {
                _logger.LogDebug(
                    "Cached response for idempotency key {Key}, StatusCode: {StatusCode}, Expiration: {Expiration}",
                    key, statusCode, expiration);
            }
            else
            {
                _logger.LogWarning("Failed to cache response for idempotency key {Key}", key);
            }
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection error while setting idempotency key {Key}", key);
            throw;
        }
    }

    /// <summary>
    /// Builds the full Redis key with the configured prefix.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <returns>The full Redis key with prefix.</returns>
    private string BuildRedisKey(string key)
    {
        var prefix = string.IsNullOrWhiteSpace(_settings.KeyPrefix) 
            ? DefaultKeyPrefix 
            : _settings.KeyPrefix;
        
        return $"{prefix}{key}";
    }
}

/// <summary>
/// Configuration settings for Redis idempotency service.
/// </summary>
public class RedisIdempotencySettings
{
    /// <summary>
    /// Gets or sets the Redis connection string.
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>
    /// Gets or sets the Redis database index to use.
    /// Default: 0
    /// </summary>
    public int DatabaseIndex { get; set; } = 0;

    /// <summary>
    /// Gets or sets the key prefix for idempotency entries.
    /// Default: "idempotency:"
    /// </summary>
    public string KeyPrefix { get; set; } = RedisIdempotencyService.DefaultKeyPrefix;

    /// <summary>
    /// Gets or sets the default expiration time for idempotency entries.
    /// Default: 24 hours
    /// </summary>
    public TimeSpan DefaultExpiration { get; set; } = RedisIdempotencyService.DefaultExpiration;
}
