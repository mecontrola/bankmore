using BankMore.Services.Transfer.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankMore.Services.Transfer.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for write (command) operations.
/// Implements CQRS write side with full transaction support.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="TransferWriteDbContext"/> class.
/// </remarks>
/// <param name="options">The options to be used by the DbContext.</param>
public class TransferWriteDbContext(DbContextOptions<TransferWriteDbContext> options)
    : DbContext(options)
{
    /// <summary>
    /// Gets or sets the DbSet for Transfer entities.
    /// </summary>
    public DbSet<TransferEntity> Transfers { get; set; } = null!;

    /// <summary>
    /// Configures the model using entity configurations from this assembly.
    /// </summary>
    /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TransferWriteDbContext).Assembly);
    }
}
