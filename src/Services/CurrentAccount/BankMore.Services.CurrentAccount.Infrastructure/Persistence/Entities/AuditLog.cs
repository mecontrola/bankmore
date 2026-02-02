using System.Security.Cryptography;
using System.Text;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;

/// <summary>
/// Represents an audit log entry for tracking all write operations.
/// Contains the 5W1H (Who, What, When, Where, Why, How) information
/// with a digital signature for integrity verification.
/// </summary>
public class AuditLog
{
  /// <summary>
  /// Gets or sets the unique identifier for the audit log entry.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Gets or sets the action performed (e.g., CREATE, UPDATE, DELETE).
  /// </summary>
  public string Action { get; set; } = null!;

  /// <summary>
  /// Gets or sets the type of entity affected (e.g., CurrentAccount, Transaction).
  /// </summary>
  public string EntityType { get; set; } = null!;

  /// <summary>
  /// Gets or sets the identifier of the affected entity.
  /// </summary>
  public string EntityId { get; set; } = null!;

  /// <summary>
  /// Gets or sets the identifier of the user who performed the action.
  /// </summary>
  public string? UserId { get; set; }

  /// <summary>
  /// Gets or sets the name of the user who performed the action.
  /// </summary>
  public string? UserName { get; set; }

  /// <summary>
  /// Gets or sets the UTC timestamp when the action occurred.
  /// </summary>
  public DateTime Timestamp { get; set; }

  /// <summary>
  /// Gets or sets the JSON representation of the changes made.
  /// </summary>
  public string? Changes { get; set; }

  /// <summary>
  /// Gets or sets the IP address from which the request originated.
  /// </summary>
  public string? IpAddress { get; set; }

  /// <summary>
  /// Gets or sets the user agent string of the client.
  /// </summary>
  public string? UserAgent { get; set; }

  /// <summary>
  /// Gets or sets the correlation ID for request tracing.
  /// </summary>
  public string? CorrelationId { get; set; }

  /// <summary>
  /// Gets or sets the HMAC-SHA256 signature for integrity verification.
  /// </summary>
  public string Signature { get; set; } = null!;

  /// <summary>
  /// Creates a new AuditLog entry with all required fields and generates a signature.
  /// </summary>
  /// <param name="action">The action performed.</param>
  /// <param name="entityType">The type of entity affected.</param>
  /// <param name="entityId">The identifier of the affected entity.</param>
  /// <param name="userId">The identifier of the user who performed the action.</param>
  /// <param name="userName">The name of the user who performed the action.</param>
  /// <param name="changes">The JSON representation of the changes made.</param>
  /// <param name="ipAddress">The IP address from which the request originated.</param>
  /// <param name="userAgent">The user agent string of the client.</param>
  /// <param name="correlationId">The correlation ID for request tracing.</param>
  /// <param name="signingSecret">The secret key used for HMAC-SHA256 signature generation.</param>
  /// <returns>A new AuditLog instance with a generated signature.</returns>
  public static AuditLog Create(string action,
                                string entityType,
                                string entityId,
                                string? userId,
                                string? userName,
                                string? changes,
                                string? ipAddress,
                                string? userAgent,
                                string? correlationId,
                                string signingSecret)
  {
    var audit = new AuditLog
    {
      Action = action,
      EntityType = entityType,
      EntityId = entityId,
      UserId = userId,
      UserName = userName,
      Timestamp = DateTime.UtcNow,
      Changes = changes,
      IpAddress = ipAddress,
      UserAgent = userAgent,
      CorrelationId = correlationId
    };

    audit.Signature = audit.GenerateSignature(signingSecret);

    return audit;
  }

  /// <summary>
  /// Generates an HMAC-SHA256 signature for the audit log entry.
  /// </summary>
  /// <param name="secret">The secret key used for signature generation.</param>
  /// <returns>The Base64-encoded signature.</returns>
  public string GenerateSignature(string secret)
  {
    var data = $"{Action}|{EntityType}|{EntityId}|{UserId}|{Timestamp:O}|{Changes}";

    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
    var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));

    return Convert.ToBase64String(hash);
  }

  /// <summary>
  /// Verifies the integrity of the audit log entry by comparing signatures.
  /// </summary>
  /// <param name="secret">The secret key used for signature verification.</param>
  /// <returns>True if the signature is valid; otherwise, false.</returns>
  public bool VerifySignature(string secret)
  {
    var expected = GenerateSignature(secret);

    return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Signature), Encoding.UTF8.GetBytes(expected));
  }
}
