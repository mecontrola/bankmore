using BankMore.Services.CurrentAccount.Domain.Entities;
using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the Transaction entity.
/// Configures table mapping, column properties, indexes, and value conversions.
/// </summary>
public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
  /// <summary>
  /// Configures the Transaction entity.
  /// </summary>
  /// <param name="builder">The entity type builder.</param>
  public void Configure(EntityTypeBuilder<Transaction> builder)
  {
    // Table mapping
    builder.ToTable("Transaction");

    // Primary key
    builder.HasKey(t => t.Id);

    // AccountId - foreign key to CurrentAccount
    builder.Property(t => t.AccountId)
           .IsRequired();

    builder.HasIndex(t => t.AccountId);

    // Type - stored as char ('C' or 'D')
    builder.Property(t => t.Type)
           .HasConversion(
               type => (char)type,
               value => (TransactionType)value)
           .HasColumnType("char(1)")
           .IsRequired();

    // Amount - value object conversion
    builder.Property(t => t.Amount)
           .HasConversion(new MoneyConverter())
           .HasColumnType("decimal(18,2)")
           .IsRequired();

    // TransactionDate
    builder.Property(t => t.TransactionDate)
           .IsRequired();

    builder.HasIndex(t => t.TransactionDate);

    // RequestId - unique for idempotency
    builder.Property(t => t.RequestId)
           .HasMaxLength(100)
           .IsRequired();

    builder.HasIndex(t => t.RequestId)
           .IsUnique();

    // Description - optional
    builder.Property(t => t.Description)
           .HasMaxLength(500);

    // Ignore domain events (not persisted)
    builder.Ignore(t => t.DomainEvents);
  }
}
