using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BankMore.Services.Transfer.API.HealthChecks;

/// <summary>
/// Health check for database connectivity (SQLite).
/// Verifies that the database connection is available and responsive.
/// </summary>
/// <remarks>
/// Requirements: 11.2, 11.3 - Health check endpoint shall verify database connectivity
/// </remarks>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseHealthCheck"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider to resolve DbContext.</param>
    /// <param name="logger">The logger instance.</param>
    public DatabaseHealthCheck(
        IServiceProvider serviceProvider,
        ILogger<DatabaseHealthCheck> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Create a scope to resolve the DbContext
            using var scope = _serviceProvider.CreateScope();
            
            // Try to get the DbContext - it may not be registered yet during early development
            var dbContextType = scope.ServiceProvider.GetService<DbContext>();
            
            if (dbContextType == null)
            {
                _logger.LogDebug("Database health check: DbContext not yet registered, returning degraded status");
                return HealthCheckResult.Degraded(
                    "Database context not yet configured.",
                    data: new Dictionary<string, object>
                    {
                        { "Configured", false },
                        { "Status", "DbContext registration pending" }
                    });
            }

            // Attempt to execute a simple query to verify database connectivity
            var canConnect = await dbContextType.Database.CanConnectAsync(cancellationToken);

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
