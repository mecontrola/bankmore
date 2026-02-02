using BankMore.Services.Fee.Domain.ValueObjects;
using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.Fee.Domain.Entities;

/// <summary>
/// Fee entity representing a transfer fee charge.
/// </summary>
public class Fee : Entity
{
    public Guid TransferId { get; private set; }
    public Guid AccountId { get; private set; }
    public Money FeeAmount { get; private set; } = null!;
    public DateTime FeeDate { get; private set; }
    public string Description { get; private set; } = null!;

    private Fee() { }

    /// <summary>
    /// Creates a new Fee entity.
    /// </summary>
    public static Fee Create(
        Guid transferId,
        Guid accountId,
        Money feeAmount,
        string description = "Transfer fee")
    {
        if (transferId == Guid.Empty)
            throw new DomainException("Transfer ID cannot be empty", "INVALID_TRANSFER_ID");

        if (accountId == Guid.Empty)
            throw new DomainException("Account ID cannot be empty", "INVALID_ACCOUNT_ID");

        if (feeAmount.Amount <= 0)
            throw new DomainException("Fee amount must be positive", "INVALID_FEE_AMOUNT");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Description cannot be empty", "INVALID_DESCRIPTION");

        return new Fee
        {
            TransferId = transferId,
            AccountId = accountId,
            FeeAmount = feeAmount,
            FeeDate = DateTime.UtcNow,
            Description = description
        };
    }
}
