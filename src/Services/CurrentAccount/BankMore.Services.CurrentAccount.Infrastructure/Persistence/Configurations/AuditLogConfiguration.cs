using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the AuditLog entity.
/// Configures table mapping, column properties, and indexes.
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
  /// <summary>
  /// Configures the AuditLog entity.
  /// </summary>
  /// <param name="builder">The entity type builder.</param>
  public void Configure(EntityTypeBuilder<AuditLog> builder)
  {
    // Table mapping
    builder.ToTable("AuditLog");

    // Primary key
    builder.HasKey(a => a.Id);

    // Action - required, indexed for filtering
    builder.Property(a => a.Action)
           .HasMaxLength(50)
           .IsRequired();

    builder.HasIndex(a => a.Action);

    // EntityType - required, indexed for filtering
    builder.Property(a => a.EntityType)
           .HasMaxLength(100)
           .IsRequired();

    builder.HasIndex(a => a.EntityType);

    // EntityId - required, indexed for lookups
    builder.Property(a => a.EntityId)
           .HasMaxLength(100)
           .IsRequired();

    builder.HasIndex(a => a.EntityId);

    // Composite index for entity lookups
    builder.HasIndex(a => new { a.EntityType, a.EntityId });

    // UserId - optional
    builder.Property(a => a.UserId)
           .HasMaxLength(100);

    builder.HasIndex(a => a.UserId);

    // UserName - optional
    builder.Property(a => a.UserName)
           .HasMaxLength(200);

    // Timestamp - required, indexed for time-based queries
    builder.Property(a => a.Timestamp)
           .IsRequired();

    builder.HasIndex(a => a.Timestamp);

    // Changes - JSON data, can be large
    builder.Property(a => a.Changes)
           .HasColumnType("TEXT");

    // IpAddress - optional
    builder.Property(a => a.IpAddress)
           .HasMaxLength(45); // IPv6 max length

    // UserAgent - optional
    builder.Property(a => a.UserAgent)
           .HasMaxLength(500);

    // CorrelationId - optional, indexed for request tracing
    builder.Property(a => a.CorrelationId)
           .HasMaxLength(100);

    builder.HasIndex(a => a.CorrelationId);

    // Signature - required for integrity verification
    builder.Property(a => a.Signature)
           .HasMaxLength(100)
           .IsRequired();
  }
}
