using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SharedIAuditService = BankMore.Shared.Application.Services.IAuditService;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Implementation of the audit service for persisting and verifying audit log entries.
/// Uses HMAC-SHA256 signatures for integrity verification.
/// </summary>
/// <remarks>
/// Requirements: 11.4 - Provide endpoint to verify audit log integrity by recalculating signatures
/// Requirements: 11.5 - Retain audit logs for 7 years minimum as per legal requirements
/// Requirements: 11.6 - Log CRITICAL alert for tampering detection on signature verification failure
/// </remarks>
public class AuditService : IAuditService
{
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly ILogger<AuditService> _logger;
    private readonly AuditServiceSettings _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditService"/> class.
    /// </summary>
    /// <param name="dbContext">The database context for persistence operations.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="settings">The audit service settings.</param>
    public AuditService(
        BankMoreWriteDbContext dbContext,
        ILogger<AuditService> logger,
        IOptions<AuditServiceSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(settings?.Value);

        _dbContext = dbContext;
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditService"/> class with direct settings (for testing).
    /// </summary>
    /// <param name="dbContext">The database context for persistence operations.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="settings">The audit service settings.</param>
    public AuditService(
        BankMoreWriteDbContext dbContext,
        ILogger<AuditService> logger,
        AuditServiceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(settings);

        _dbContext = dbContext;
        _logger = logger;
        _settings = settings;
    }

    /// <inheritdoc />
    public async Task LogAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditLog);

        _logger.LogDebug(
            "Persisting audit log entry: Action={Action}, EntityType={EntityType}, EntityId={EntityId}, CorrelationId={CorrelationId}",
            auditLog.Action, auditLog.EntityType, auditLog.EntityId, auditLog.CorrelationId);

        await _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Audit log entry persisted: Id={Id}, Action={Action}, EntityType={EntityType}, EntityId={EntityId}",
            auditLog.Id, auditLog.Action, auditLog.EntityType, auditLog.EntityId);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<AuditLog>> GetAuditTrailAsync(
        string entityType,
        string entityId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new ArgumentException("Entity type cannot be null or empty.", nameof(entityType));
        }

        if (string.IsNullOrWhiteSpace(entityId))
        {
            throw new ArgumentException("Entity ID cannot be null or empty.", nameof(entityId));
        }

        _logger.LogDebug(
            "Retrieving audit trail: EntityType={EntityType}, EntityId={EntityId}, StartDate={StartDate}, EndDate={EndDate}",
            entityType, entityId, startDate, endDate);

        var query = _dbContext.AuditLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId);

        if (startDate.HasValue)
        {
            query = query.Where(a => a.Timestamp >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(a => a.Timestamp <= endDate.Value);
        }

        var auditLogs = await query
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved {Count} audit log entries for EntityType={EntityType}, EntityId={EntityId}",
            auditLogs.Count, entityType, entityId);

        return auditLogs;
    }

    /// <inheritdoc />
    public async Task<bool> VerifySignatureAsync(int auditLogId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Verifying signature for audit log entry: Id={Id}", auditLogId);

        var auditLog = await _dbContext.AuditLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == auditLogId, cancellationToken);

        if (auditLog == null)
        {
            _logger.LogWarning("Audit log entry not found for verification: Id={Id}", auditLogId);
            return false;
        }

        var isValid = auditLog.VerifySignature(_settings.SigningSecret);

        if (!isValid)
        {
            // Log CRITICAL alert for tampering detection as per Requirement 11.6
            _logger.LogCritical(
                "TAMPERING DETECTED: Audit log signature verification failed! Id={Id}, Action={Action}, EntityType={EntityType}, EntityId={EntityId}, Timestamp={Timestamp}, CorrelationId={CorrelationId}",
                auditLog.Id, auditLog.Action, auditLog.EntityType, auditLog.EntityId, auditLog.Timestamp, auditLog.CorrelationId);
        }
        else
        {
            _logger.LogDebug(
                "Signature verification successful for audit log entry: Id={Id}",
                auditLogId);
        }

        return isValid;
    }

    /// <inheritdoc />
    public async Task<AuditLog> CreateAndLogAsync(
        string action,
        string entityType,
        string entityId,
        string? userId,
        string? userName,
        string? changes,
        string? ipAddress,
        string? userAgent,
        string? correlationId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action cannot be null or empty.", nameof(action));
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new ArgumentException("Entity type cannot be null or empty.", nameof(entityType));
        }

        if (string.IsNullOrWhiteSpace(entityId))
        {
            throw new ArgumentException("Entity ID cannot be null or empty.", nameof(entityId));
        }

        _logger.LogDebug(
            "Creating audit log entry: Action={Action}, EntityType={EntityType}, EntityId={EntityId}, UserId={UserId}, CorrelationId={CorrelationId}",
            action, entityType, entityId, userId, correlationId);

        var auditLog = AuditLog.Create(
            action,
            entityType,
            entityId,
            userId,
            userName,
            changes,
            ipAddress,
            userAgent,
            correlationId,
            _settings.SigningSecret);

        await LogAsync(auditLog, cancellationToken);

        return auditLog;
    }

    /// <summary>
    /// Explicit implementation of the shared IAuditService.CreateAndLogAsync method.
    /// This allows the middleware to use the shared interface while the service-specific
    /// interface can return the created AuditLog entity.
    /// </summary>
    async Task SharedIAuditService.CreateAndLogAsync(
        string action,
        string entityType,
        string entityId,
        string? userId,
        string? userName,
        string? changes,
        string? ipAddress,
        string? userAgent,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        await CreateAndLogAsync(action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, cancellationToken);
    }
}

/// <summary>
/// Configuration settings for the audit service.
/// </summary>
public class AuditServiceSettings
{
    /// <summary>
    /// Gets or sets the secret key used for HMAC-SHA256 signature generation and verification.
    /// This should be a strong, randomly generated key stored securely.
    /// </summary>
    /// <remarks>
    /// IMPORTANT: This secret must be kept confidential and should be loaded from
    /// a secure configuration source (e.g., environment variables, Azure Key Vault).
    /// </remarks>
    public string SigningSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the retention period for audit logs in years.
    /// Default: 7 years as per legal requirements (Requirement 11.5).
    /// </summary>
    public int RetentionYears { get; set; } = 7;
}
