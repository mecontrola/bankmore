using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for CurrentAccount aggregate write operations.
/// Uses EF Core for all command (write) operations with full transaction support.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CurrentAccountRepository"/> class.
/// </remarks>
/// <param name="context">The EF Core write database context.</param>
public class CurrentAccountRepository(BankMoreWriteDbContext context) : ICurrentAccountRepository
{
  private readonly BankMoreWriteDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

  /// <inheritdoc />
  public async Task<CurrentAccountEntity?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken = default)
    => await _context.Accounts
                     .Include(a => a.Transactions)
                     .FirstOrDefaultAsync(a => a.AccountId == accountId, cancellationToken);

  /// <inheritdoc />
  public async Task<CurrentAccountEntity?> GetByDocumentAsync(Document document, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(document);

    return await _context.Accounts
                         .Include(a => a.Transactions)
                         .FirstOrDefaultAsync(a => a.Document == document, cancellationToken);
  }

  /// <inheritdoc />
  public async Task<CurrentAccountEntity?> GetByAccountNumberAsync(AccountNumber accountNumber, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(accountNumber);

    return await _context.Accounts
                         .Include(a => a.Transactions)
                         .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, cancellationToken);
  }

  /// <inheritdoc />
  public async Task AddAsync(CurrentAccountEntity account, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(account);

    await _context.Accounts.AddAsync(account, cancellationToken);
    await _context.SaveChangesAsync(cancellationToken);
  }

  /// <inheritdoc />
  public async Task UpdateAsync(CurrentAccountEntity account, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(account);

    _context.Accounts.Update(account);

    await _context.SaveChangesAsync(cancellationToken);
  }

  /// <inheritdoc />
  public async Task<bool> ExistsAsync(Document document, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(document);

    return await _context.Accounts
                         .AnyAsync(a => a.Document == document, cancellationToken);
  }
}
