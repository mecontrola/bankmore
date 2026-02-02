using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the IdempotencyRecord entity.
/// Configures table mapping, column properties, and indexes.
/// </summary>
public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
  /// <summary>
  /// Configures the IdempotencyRecord entity.
  /// </summary>
  /// <param name="builder">The entity type builder.</param>
  public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
  {
    // Table mapping
    builder.ToTable("Idempotency");

    // Primary key - the idempotency key itself
    builder.HasKey(i => i.Id);

    // Id (Idempotency Key) - string primary key
    builder.Property(i => i.Id)
           .HasMaxLength(100)
           .IsRequired();

    // ResponseBody - JSON response, can be large
    builder.Property(i => i.ResponseBody)
           .HasColumnType("TEXT")
           .IsRequired();

    // StatusCode - HTTP status code
    builder.Property(i => i.StatusCode)
           .IsRequired();

    // CreatedAt - required, indexed for cleanup operations
    builder.Property(i => i.CreatedAt)
           .IsRequired();

    builder.HasIndex(i => i.CreatedAt);

    // ExpiresAt - required, indexed for expiration queries
    builder.Property(i => i.ExpiresAt)
           .IsRequired();

    builder.HasIndex(i => i.ExpiresAt);
  }
}
