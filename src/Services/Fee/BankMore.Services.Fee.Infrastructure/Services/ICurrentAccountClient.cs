namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// Client interface for Current Account API operations.
/// </summary>
public interface ICurrentAccountClient
{
    /// <summary>
    /// Debits an amount from the specified account.
    /// </summary>
    Task<bool> DebitAccountAsync(Guid accountId, decimal amount, string requestId, CancellationToken ct = default);
}
