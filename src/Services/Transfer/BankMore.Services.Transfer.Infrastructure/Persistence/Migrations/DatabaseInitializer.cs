using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.Transfer.Infrastructure.Persistence.Migrations;

/// <summary>
/// Service for initializing and migrating the Transfer database.
/// Supports both EF Core migrations and manual SQL script execution.
/// </summary>
public class DatabaseInitializer
{
    private readonly TransferWriteDbContext _context;
    private readonly ILogger<DatabaseInitializer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInitializer"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger instance.</param>
    public DatabaseInitializer(TransferWriteDbContext context, ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Ensures the database is created and all migrations are applied.
    /// Uses EF Core's EnsureCreated for development scenarios.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Initializing Transfer database...");

            // For development with SQLite, use EnsureCreated
            // This will create the database and all tables based on the DbContext configuration
            var created = await _context.Database.EnsureCreatedAsync(cancellationToken);

            if (created)
            {
                _logger.LogInformation("Transfer database created successfully with all tables.");
            }
            else
            {
                _logger.LogInformation("Transfer database already exists.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while initializing the Transfer database.");
            throw;
        }
    }

    /// <summary>
    /// Applies pending EF Core migrations to the database.
    /// Use this for production scenarios with proper migration tracking.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Applying Transfer database migrations...");

            var pendingMigrations = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
            var pendingList = pendingMigrations.ToList();

            if (pendingList.Count > 0)
            {
                _logger.LogInformation("Found {Count} pending migrations: {Migrations}",
                    pendingList.Count, string.Join(", ", pendingList));

                await _context.Database.MigrateAsync(cancellationToken);

                _logger.LogInformation("All migrations applied successfully.");
            }
            else
            {
                _logger.LogInformation("No pending migrations found.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while applying migrations.");
            throw;
        }
    }

    /// <summary>
    /// Checks if the database can be connected to.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the database is accessible; otherwise, false.</returns>
    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Database.CanConnectAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to connect to Transfer database.");
            return false;
        }
    }

    /// <summary>
    /// Gets the list of applied migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of applied migration names.</returns>
    public async Task<IEnumerable<string>> GetAppliedMigrationsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Database.GetAppliedMigrationsAsync(cancellationToken);
    }

    /// <summary>
    /// Gets the list of pending migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of pending migration names.</returns>
    public async Task<IEnumerable<string>> GetPendingMigrationsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Database.GetPendingMigrationsAsync(cancellationToken);
    }
}
