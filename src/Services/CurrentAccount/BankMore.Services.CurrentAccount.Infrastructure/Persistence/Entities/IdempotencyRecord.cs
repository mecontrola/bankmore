namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;

/// <summary>
/// Represents an idempotency record for caching responses to write operations.
/// Ensures that duplicate requests with the same idempotency key return the same response.
/// </summary>
public class IdempotencyRecord
{
  /// <summary>
  /// Gets or sets the idempotency key (primary key).
  /// This is the value from the X-Idempotency-Key header.
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Gets or sets the cached response body as JSON.
  /// </summary>
  public string ResponseBody { get; set; } = null!;

  /// <summary>
  /// Gets or sets the HTTP status code of the cached response.
  /// </summary>
  public int StatusCode { get; set; }

  /// <summary>
  /// Gets or sets the UTC timestamp when the record was created.
  /// </summary>
  public DateTime CreatedAt { get; set; }

  /// <summary>
  /// Gets or sets the UTC timestamp when the record expires.
  /// Default expiration is 24 hours from creation.
  /// </summary>
  public DateTime ExpiresAt { get; set; }

  /// <summary>
  /// Creates a new IdempotencyRecord with the specified parameters.
  /// </summary>
  /// <param name="idempotencyKey">The idempotency key from the request header.</param>
  /// <param name="responseBody">The JSON response body to cache.</param>
  /// <param name="statusCode">The HTTP status code of the response.</param>
  /// <param name="expiration">The duration until the record expires.</param>
  /// <returns>A new IdempotencyRecord instance.</returns>
  public static IdempotencyRecord Create(string idempotencyKey,
                                         string responseBody,
                                         int statusCode,
                                         TimeSpan expiration)
  {
    var now = DateTime.UtcNow;
    return new()
    {
      Id = idempotencyKey,
      ResponseBody = responseBody,
      StatusCode = statusCode,
      CreatedAt = now,
      ExpiresAt = now.Add(expiration)
    };
  }

  /// <summary>
  /// Checks if the idempotency record has expired.
  /// </summary>
  /// <returns>True if the record has expired; otherwise, false.</returns>
  public bool IsExpired()
    => DateTime.UtcNow > ExpiresAt;
}
