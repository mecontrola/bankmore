using Microsoft.EntityFrameworkCore;

namespace BankMore.Services.Fee.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for Fee write operations.
/// </summary>
public class FeeWriteDbContext : DbContext
{
    public DbSet<Domain.Entities.Fee> Fees => Set<Domain.Entities.Fee>();

    public FeeWriteDbContext(DbContextOptions<FeeWriteDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FeeWriteDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
