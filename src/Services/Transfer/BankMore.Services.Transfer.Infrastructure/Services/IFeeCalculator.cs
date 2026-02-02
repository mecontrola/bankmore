using BankMore.Services.Transfer.Domain.ValueObjects;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Interface for calculating transfer fees.
/// </summary>
public interface IFeeCalculator
{
    /// <summary>
    /// Calculates the fee for a given transfer amount.
    /// </summary>
    /// <param name="transferAmount">The transfer amount to calculate the fee for.</param>
    /// <returns>The calculated fee as a Money value object.</returns>
    Money Calculate(Money transferAmount);
}
