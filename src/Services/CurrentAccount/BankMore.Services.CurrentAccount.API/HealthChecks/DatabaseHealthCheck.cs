using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BankMore.Services.CurrentAccount.API.HealthChecks;

/// <summary>
/// Health check for database connectivity (SQLite/Oracle).
/// Verifies that the database connection is available and responsive.
/// </summary>
/// <remarks>
/// Requirements: 13.3 - Health check endpoint shall verify database connectivity
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="DatabaseHealthCheck"/> class.
/// </remarks>
/// <param name="dbContext">The database context to check.</param>
/// <param name="logger">The logger instance.</param>
public class DatabaseHealthCheck(BankMoreWriteDbContext dbContext, ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    private readonly BankMoreWriteDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    private readonly ILogger<DatabaseHealthCheck> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // Attempt to execute a simple query to verify database connectivity
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

            if (canConnect)
            {
                _logger.LogDebug("Database health check passed");
                return HealthCheckResult.Healthy("Database connection is healthy.");
            }

            _logger.LogWarning("Database health check failed: Cannot connect to database");

            return HealthCheckResult.Unhealthy("Cannot connect to database.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed with exception");
            return HealthCheckResult.Unhealthy(
                "Database health check failed.",
                exception: ex,
                data: new Dictionary<string, object>
                {
                    { "Error", ex.Message }
                });
        }
    }
}
