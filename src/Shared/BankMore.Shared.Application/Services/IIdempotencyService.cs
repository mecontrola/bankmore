using System;
using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.Services;

/// <summary>
/// Interface for idempotency service operations.
/// Implementations should cache responses for write operations
/// to ensure idempotent behavior across retries.
/// </summary>
/// <remarks>
/// Requirements: 6.3 - Cache response with idempotency key for 24 hours
/// Requirements: 6.5 - Use Redis for distributed caching of idempotency records
/// </remarks>
public interface IIdempotencyService
{
    /// <summary>
    /// Retrieves a cached response for the specified idempotency key.
    /// </summary>
    /// <param name="key">The idempotency key to look up.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The cached IdempotencyResult if found; null if not found or expired.</returns>
    Task<IdempotencyResult?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a response with the specified idempotency key.
    /// </summary>
    /// <param name="key">The idempotency key to store.</param>
    /// <param name="responseBody">The serialized response body to cache.</param>
    /// <param name="statusCode">The HTTP status code of the response.</param>
    /// <param name="expiration">The time span after which the cached entry expires.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    Task SetAsync(string key, string responseBody, int statusCode, TimeSpan expiration, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a cached idempotency response.
/// </summary>
public class IdempotencyResult
{
    /// <summary>
    /// Gets or sets the cached response body (JSON serialized).
    /// </summary>
    public string ResponseBody { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the HTTP status code of the cached response.
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the response was cached.
    /// </summary>
    public DateTime Timestamp { get; set; }
}
