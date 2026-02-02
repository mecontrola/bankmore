using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the DataProcessingConsent entity.
/// Configures table mapping, column properties, and indexes.
/// </summary>
public class DataProcessingConsentConfiguration : IEntityTypeConfiguration<DataProcessingConsent>
{
  /// <summary>
  /// Configures the DataProcessingConsent entity.
  /// </summary>
  /// <param name="builder">The entity type builder.</param>
  public void Configure(EntityTypeBuilder<DataProcessingConsent> builder)
  {
    // Table mapping
    builder.ToTable("DataProcessingConsent");

    // Primary key
    builder.HasKey(c => c.Id);

    // AccountId - required, indexed for lookups
    builder.Property(c => c.AccountId)
           .IsRequired();

    builder.HasIndex(c => c.AccountId);

    // LegalBasis - required
    builder.Property(c => c.LegalBasis)
           .HasMaxLength(100)
           .IsRequired();

    // Purpose - required
    builder.Property(c => c.Purpose)
           .HasMaxLength(200)
           .IsRequired();

    // ConsentDate - required, indexed for time-based queries
    builder.Property(c => c.ConsentDate)
           .IsRequired();

    builder.HasIndex(c => c.ConsentDate);

    // RevokedDate - optional
    builder.Property(c => c.RevokedDate);

    // IsActive - required, indexed for filtering active consents
    builder.Property(c => c.IsActive)
           .IsRequired();

    builder.HasIndex(c => c.IsActive);

    // Composite index for active consents by account
    builder.HasIndex(c => new { c.AccountId, c.IsActive });

    // ConsentText - optional, can be large
    builder.Property(c => c.ConsentText)
           .HasColumnType("TEXT");

    // IpAddress - required
    builder.Property(c => c.IpAddress)
           .HasMaxLength(45) // IPv6 max length
           .IsRequired();
  }
}
