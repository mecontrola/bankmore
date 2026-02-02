using BankMore.Services.Fee.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BankMore.Services.Fee.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IFeeRepository for write operations.
/// </summary>
public class FeeRepository : IFeeRepository
{
    private readonly FeeWriteDbContext _context;

    public FeeRepository(FeeWriteDbContext context)
    {
        _context = context;
    }

    public async Task<Domain.Entities.Fee?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default)
    {
        return await _context.Fees
            .FirstOrDefaultAsync(f => f.TransferId == transferId, ct);
    }

    public async Task<bool> ExistsAsync(Guid transferId, CancellationToken ct = default)
    {
        return await _context.Fees
            .AnyAsync(f => f.TransferId == transferId, ct);
    }

    public async Task AddAsync(Domain.Entities.Fee fee, CancellationToken ct = default)
    {
        await _context.Fees.AddAsync(fee, ct);
        await _context.SaveChangesAsync(ct);
    }
}
