using BankMore.Services.Transfer.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.Transfer.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the Transfer entity.
/// Configures table mapping, column properties, indexes, and constraints.
/// </summary>
public class TransferConfiguration : IEntityTypeConfiguration<TransferEntity>
{
    /// <summary>
    /// Configures the Transfer entity.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<TransferEntity> builder)
    {
        // Table mapping
        builder.ToTable("Transfer");

        // Primary key
        builder.HasKey(t => t.Id);

        // TransferId - unique identifier (GUID stored as TEXT)
        builder.Property(t => t.TransferId)
               .HasMaxLength(36)
               .IsRequired();

        builder.HasIndex(t => t.TransferId)
               .IsUnique();

        // SourceAccountId - GUID stored as TEXT
        builder.Property(t => t.SourceAccountId)
               .HasMaxLength(36)
               .IsRequired();

        builder.HasIndex(t => t.SourceAccountId);

        // SourceAccountNumber
        builder.Property(t => t.SourceAccountNumber)
               .HasMaxLength(20)
               .IsRequired();

        // DestinationAccountNumber
        builder.Property(t => t.DestinationAccountNumber)
               .HasMaxLength(20)
               .IsRequired();

        // Amount - must be positive
        builder.Property(t => t.Amount)
               .HasColumnType("REAL")
               .IsRequired();

        // Fee - must be non-negative
        builder.Property(t => t.Fee)
               .HasColumnType("REAL")
               .IsRequired();

        // TotalAmount - must be positive
        builder.Property(t => t.TotalAmount)
               .HasColumnType("REAL")
               .IsRequired();

        // Status - stored as TEXT
        builder.Property(t => t.Status)
               .HasMaxLength(20)
               .IsRequired()
               .HasDefaultValue("Completed");

        builder.HasIndex(t => t.Status);

        // TransferDate
        builder.Property(t => t.TransferDate)
               .IsRequired();

        builder.HasIndex(t => t.TransferDate);

        // RequestId - unique for idempotency
        builder.Property(t => t.RequestId)
               .HasMaxLength(100)
               .IsRequired();

        builder.HasIndex(t => t.RequestId)
               .IsUnique();

        // Description - optional
        builder.Property(t => t.Description)
               .HasMaxLength(500);
    }
}
