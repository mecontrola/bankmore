using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the CurrentAccount entity.
/// Configures table mapping, column properties, indexes, and relationships.
/// </summary>
public class CurrentAccountConfiguration : IEntityTypeConfiguration<CurrentAccountEntity>
{
  /// <summary>
  /// Configures the CurrentAccount entity.
  /// </summary>
  /// <param name="builder">The entity type builder.</param>
  public void Configure(EntityTypeBuilder<CurrentAccountEntity> builder)
  {
    // Table mapping
    builder.ToTable("CurrentAccount");

    // Primary key
    builder.HasKey(a => a.Id);

    // AccountId (GUID) - unique identifier
    builder.Property(a => a.AccountId)
           .IsRequired();

    builder.HasIndex(a => a.AccountId)
           .IsUnique();

    // AccountNumber - value object conversion with unique index
    builder.Property(a => a.AccountNumber)
           .HasConversion(new AccountNumberConverter())
           .HasMaxLength(20)
           .IsRequired();

    builder.HasIndex(a => a.AccountNumber)
           .IsUnique();

    // Document - value object conversion with unique index
    builder.Property(a => a.Document)
           .HasConversion(new DocumentConverter())
           .HasMaxLength(11)
           .IsRequired();

    builder.HasIndex(a => a.Document)
           .IsUnique();

    // Name
    builder.Property(a => a.Name)
           .HasMaxLength(200)
           .IsRequired();

    // PasswordHash
    builder.Property(a => a.PasswordHash)
           .HasMaxLength(500)
           .IsRequired();

    // IsActive - index for filtering active accounts
    builder.Property(a => a.IsActive)
           .IsRequired();

    builder.HasIndex(a => a.IsActive);

    // Timestamps
    builder.Property(a => a.CreatedAt)
           .IsRequired();

    builder.Property(a => a.UpdatedAt);

    builder.Property(a => a.DeletedAt);

    // Relationship with Transactions
    builder.HasMany(a => a.Transactions)
           .WithOne()
           .HasForeignKey(t => t.AccountId)
           .HasPrincipalKey(a => a.AccountId)
           .OnDelete(DeleteBehavior.Cascade);

    // Ignore domain events (not persisted)
    builder.Ignore(a => a.DomainEvents);
  }
}
