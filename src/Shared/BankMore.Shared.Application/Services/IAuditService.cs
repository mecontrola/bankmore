using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.Services;

/// <summary>
/// Interface for audit service operations.
/// Implementations should persist audit log entries with digital signatures
/// for compliance and integrity verification.
/// </summary>
/// <remarks>
/// This is a shared interface for cross-cutting audit concerns.
/// Service-specific implementations should provide the actual persistence logic.
/// 
/// Requirements: 2.3 - WHEN a write operation is performed, THE Audit_Middleware SHALL capture 
/// the operation details including who, what, when, where, and how.
/// Requirements: 11.1 - WHEN any write operation occurs, THE System SHALL create an audit log entry
/// Requirements: 11.2 - THE Audit_Log SHALL include IP address, user agent, and correlation ID
/// </remarks>
public interface IAuditService
{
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
    /// <returns>A task representing the asynchronous operation.</returns>
    Task CreateAndLogAsync(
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
