using BankMore.Services.Transfer.Domain.ValueObjects;
using Microsoft.Extensions.Configuration;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Calculates transfer fees based on a configurable percentage with minimum and maximum bounds.
/// Fee settings are read from configuration under the "TransferFee" section:
/// - Percentage: The fee percentage (e.g., 0.5 for 0.5%)
/// - Minimum: The minimum fee amount
/// - Maximum: The maximum fee amount
/// </summary>
public class PercentageFeeCalculator : IFeeCalculator
{
    private readonly decimal _feePercentage;
    private readonly decimal _minimumFee;
    private readonly decimal _maximumFee;

    /// <summary>
    /// Initializes a new instance of the PercentageFeeCalculator.
    /// </summary>
    /// <param name="configuration">The configuration to read fee settings from.</param>
    public PercentageFeeCalculator(IConfiguration configuration)
    {
        _feePercentage = configuration.GetValue<decimal>("TransferFee:Percentage", 0.5m);
        _minimumFee = configuration.GetValue<decimal>("TransferFee:Minimum", 1.00m);
        _maximumFee = configuration.GetValue<decimal>("TransferFee:Maximum", 50.00m);
    }

    /// <summary>
    /// Calculates the fee for a given transfer amount.
    /// The fee is calculated as a percentage of the transfer amount, then clamped
    /// between the minimum and maximum fee bounds, and rounded to 2 decimal places.
    /// </summary>
    /// <param name="transferAmount">The transfer amount to calculate the fee for.</param>
    /// <returns>The calculated fee as a Money value object.</returns>
    public Money Calculate(Money transferAmount)
    {
        // Calculate fee as percentage of transfer amount
        var calculatedFee = transferAmount.Amount * (_feePercentage / 100);
        
        // Apply minimum and maximum bounds
        var fee = Math.Max(_minimumFee, Math.Min(calculatedFee, _maximumFee));
        
        // Round to 2 decimal places and create Money value object
        return Money.Create(Math.Round(fee, 2));
    }
}
