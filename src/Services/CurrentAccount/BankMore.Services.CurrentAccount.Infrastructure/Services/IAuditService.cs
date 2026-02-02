using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using SharedIAuditService = BankMore.Shared.Application.Services.IAuditService;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Interface for audit service operations specific to the Current Account service.
/// Extends the shared IAuditService with additional methods for audit log management.
/// Implementations should persist audit log entries with digital signatures
/// for compliance and integrity verification.
/// </summary>
/// <remarks>
/// Requirements: 11.4 - Provide endpoint to verify audit log integrity
/// Requirements: 11.5 - Retain audit logs for 7 years minimum
/// </remarks>
public interface IAuditService : SharedIAuditService
{
    /// <summary>
    /// Persists an audit log entry to the database.
    /// </summary>
    /// <param name="auditLog">The audit log entry to persist.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task LogAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the audit trail for a specific entity.
    /// </summary>
    /// <param name="entityType">The type of entity to query (e.g., "CurrentAccount", "Transaction").</param>
    /// <param name="entityId">The identifier of the entity.</param>
    /// <param name="startDate">Optional start date for filtering (inclusive).</param>
    /// <param name="endDate">Optional end date for filtering (inclusive).</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A collection of audit log entries matching the criteria.</returns>
    Task<IEnumerable<AuditLog>> GetAuditTrailAsync(
        string entityType,
        string entityId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies the integrity of an audit log entry by recalculating its signature.
    /// </summary>
    /// <param name="auditLogId">The identifier of the audit log entry to verify.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>True if the signature is valid; false if tampering is detected.</returns>
    /// <remarks>
    /// If verification fails, a CRITICAL alert should be logged for tampering detection
    /// as per Requirement 11.6.
    /// </remarks>
    Task<bool> VerifySignatureAsync(int auditLogId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates and persists a new audit log entry with automatic signature generation.
    /// </summary>
    /// <param name="action">The action performed (e.g., CREATE, UPDATE, DELETE).</param>
    /// <param name="entityType">The type of entity affected.</param>
    /// <param name="entityId">The identifier of the affected entity.</param>
    /// <param name="userId">The identifier of the user who performed the action.</param>
    /// <param name="userName">The name of the user who performed the action.</param>
    /// <param name="changes">The JSON representation of the changes made.</param>
    /// <param name="ipAddress">The IP address from which the request originated.</param>
    /// <param name="userAgent">The user agent string of the client.</param>
    /// <param name="correlationId">The correlation ID for request tracing.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The created audit log entry.</returns>
    new Task<AuditLog> CreateAndLogAsync(
        string action,
        string entityType,
        string entityId,
        string? userId,
        string? userName,
        string? changes,
        string? ipAddress,
        string? userAgent,
        string? correlationId,
        CancellationToken cancellationToken = default);
}
