using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using System;
using System.Threading;
using System.Threading.Tasks;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Domain.Repositories;

/// <summary>
/// Repository interface for CurrentAccount aggregate write operations.
/// Follows the Repository pattern for CQRS command side.
/// </summary>
public interface ICurrentAccountRepository
{
    /// <summary>
    /// Gets a CurrentAccount by its unique identifier (AccountId GUID).
    /// </summary>
    /// <param name="accountId">The unique account identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The CurrentAccount if found; otherwise, null.</returns>
    Task<CurrentAccountEntity?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a CurrentAccount by the holder's document (CPF).
    /// </summary>
    /// <param name="document">The document value object.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The CurrentAccount if found; otherwise, null.</returns>
    Task<CurrentAccountEntity?> GetByDocumentAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a CurrentAccount by its account number.
    /// </summary>
    /// <param name="accountNumber">The account number value object.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The CurrentAccount if found; otherwise, null.</returns>
    Task<CurrentAccountEntity?> GetByAccountNumberAsync(AccountNumber accountNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new CurrentAccount to the repository.
    /// </summary>
    /// <param name="account">The account to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AddAsync(CurrentAccountEntity account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing CurrentAccount in the repository.
    /// </summary>
    /// <param name="account">The account to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateAsync(CurrentAccountEntity account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an account with the specified document already exists.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if an account with the document exists; otherwise, false.</returns>
    Task<bool> ExistsAsync(Document document, CancellationToken cancellationToken = default);
}
