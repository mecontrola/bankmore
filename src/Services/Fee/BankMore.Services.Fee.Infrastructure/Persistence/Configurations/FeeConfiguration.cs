using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Services.Fee.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for Fee entity.
/// </summary>
public class FeeConfiguration : IEntityTypeConfiguration<Domain.Entities.Fee>
{
    public void Configure(EntityTypeBuilder<Domain.Entities.Fee> builder)
    {
        builder.ToTable("Fee");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.TransferId)
            .IsRequired();
        builder.HasIndex(f => f.TransferId).IsUnique();

        builder.Property(f => f.AccountId)
            .IsRequired();
        builder.HasIndex(f => f.AccountId);

        builder.OwnsOne(f => f.FeeAmount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("FeeAmount").IsRequired();
            money.Property(m => m.Currency).HasColumnName("Currency").HasMaxLength(3).IsRequired();
        });

        builder.Property(f => f.FeeDate)
            .IsRequired();
        builder.HasIndex(f => f.FeeDate);

        builder.Property(f => f.Description)
            .HasMaxLength(200)
            .IsRequired();

        builder.Ignore(f => f.DomainEvents);
    }
}
