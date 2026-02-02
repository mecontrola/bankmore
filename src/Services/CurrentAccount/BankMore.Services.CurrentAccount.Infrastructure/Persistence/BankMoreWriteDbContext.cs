using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;
using TransactionEntity = BankMore.Services.CurrentAccount.Domain.Entities.Transaction;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for write (command) operations.
/// Implements CQRS write side with full transaction support.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="BankMoreWriteDbContext"/> class.
/// </remarks>
/// <param name="options">The options to be used by the DbContext.</param>
public class BankMoreWriteDbContext(DbContextOptions<BankMoreWriteDbContext> options)
  : DbContext(options)
{
  /// <summary>
  /// Gets or sets the DbSet for CurrentAccount entities.
  /// </summary>
  public DbSet<CurrentAccountEntity> Accounts { get; set; } = null!;

  /// <summary>
  /// Gets or sets the DbSet for Transaction entities.
  /// </summary>
  public DbSet<TransactionEntity> Transactions { get; set; } = null!;

  /// <summary>
  /// Gets or sets the DbSet for AuditLog entities.
  /// </summary>
  public DbSet<AuditLog> AuditLogs { get; set; } = null!;

  /// <summary>
  /// Gets or sets the DbSet for IdempotencyRecord entities.
  /// </summary>
  public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; } = null!;

  /// <summary>
  /// Gets or sets the DbSet for DataProcessingConsent entities.
  /// </summary>
  public DbSet<DataProcessingConsent> DataProcessingConsents { get; set; } = null!;

  /// <summary>
  /// Configures the model using entity configurations from this assembly.
  /// </summary>
  /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    // Apply all entity configurations from this assembly
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankMoreWriteDbContext).Assembly);
  }
}
