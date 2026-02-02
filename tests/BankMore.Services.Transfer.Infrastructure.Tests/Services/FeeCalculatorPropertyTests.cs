using System.Globalization;
using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Services.Transfer.Infrastructure.Services;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Microsoft.Extensions.Configuration;

namespace BankMore.Services.Transfer.Infrastructure.Tests.Services;

/// <summary>
/// Feature: transfer-api, Property Tests for Fee Calculator
/// 
/// Property 2: Fee and Total Amount Calculation Invariant
/// *For any* transfer amount, the calculated totalAmount SHALL equal amount + fee, where fee 
/// is calculated according to the fee policy (percentage with min/max bounds). The fee SHALL 
/// always be non-negative and the totalAmount SHALL always be greater than the amount.
/// 
/// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
/// </summary>
public class FeeCalculatorPropertyTests
{
    private readonly IConfiguration _defaultConfiguration;
    private readonly PercentageFeeCalculator _calculator;
    
    // Default fee configuration: 0.5% fee, min 1.00, max 50.00
    private const decimal DefaultFeePercentage = 0.5m;
    private const decimal DefaultMinimumFee = 1.00m;
    private const decimal DefaultMaximumFee = 50.00m;

    public FeeCalculatorPropertyTests()
    {
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", DefaultFeePercentage.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Minimum", DefaultMinimumFee.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Maximum", DefaultMaximumFee.ToString(CultureInfo.InvariantCulture) }
        };

        _defaultConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
            
        _calculator = new PercentageFeeCalculator(_defaultConfiguration);
    }

    #region Property 2: Fee and Total Amount Calculation Invariant

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, totalAmount SHALL equal amount + fee.
    /// This is the fundamental invariant that ensures the total amount calculation is correct.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TotalAmount_ShouldEqual_AmountPlusFee(PositiveInt amountCents)
    {
        // Generate a positive amount from cents to avoid floating point issues
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Verify the invariant: totalAmount = amount + fee
        return totalAmount.Amount == transferAmount.Amount + fee.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, the fee SHALL always be non-negative.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldAlwaysBeNonNegative(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee must be non-negative (>= 0)
        return fee.Amount >= 0;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, totalAmount SHALL always be greater than the amount.
    /// This ensures the fee is always positive (since totalAmount = amount + fee).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TotalAmount_ShouldAlwaysBeGreaterThanAmount(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Total amount must be strictly greater than the transfer amount
        return totalAmount.Amount > transferAmount.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, the fee SHALL be at least the minimum fee.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeAtLeastMinimumFee(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee must be at least the minimum fee
        return fee.Amount >= DefaultMinimumFee;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, the fee SHALL not exceed the maximum fee.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldNotExceedMaximumFee(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee must not exceed the maximum fee
        return fee.Amount <= DefaultMaximumFee;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any positive transfer amount, the fee SHALL be bounded: minimumFee &lt;= fee &lt;= maximumFee.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeBoundedByMinAndMax(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee must be within bounds
        return fee.Amount >= DefaultMinimumFee && fee.Amount <= DefaultMaximumFee;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount where the calculated percentage fee is within bounds,
    /// the fee SHALL equal the percentage of the transfer amount (rounded to 2 decimal places).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_WhenWithinBounds_ShouldEqualPercentageOfAmount(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Calculate expected percentage fee
        var expectedPercentageFee = Math.Round(transferAmount.Amount * (DefaultFeePercentage / 100), 2);
        
        // If the percentage fee is within bounds, it should equal the calculated fee
        if (expectedPercentageFee >= DefaultMinimumFee && expectedPercentageFee <= DefaultMaximumFee)
        {
            return fee.Amount == expectedPercentageFee;
        }
        
        // If outside bounds, the fee should be clamped to min or max
        if (expectedPercentageFee < DefaultMinimumFee)
        {
            return fee.Amount == DefaultMinimumFee;
        }
        
        return fee.Amount == DefaultMaximumFee;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount, the fee SHALL be rounded to exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeRoundedToTwoDecimalPlaces(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Verify the fee has at most 2 decimal places by checking if 
        // multiplying by 100 gives a whole number
        var multiplied = fee.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount, the totalAmount SHALL be rounded to exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TotalAmount_ShouldBeRoundedToTwoDecimalPlaces(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Verify the total amount has at most 2 decimal places
        var multiplied = totalAmount.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount, the fee calculation SHALL be deterministic - 
    /// the same amount should always produce the same fee.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeDeterministic(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee1 = _calculator.Calculate(transferAmount);
        var fee2 = _calculator.Calculate(transferAmount);
        var fee3 = _calculator.Calculate(transferAmount);
        
        // Same input should always produce the same output
        return fee1.Amount == fee2.Amount && fee2.Amount == fee3.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount, the fee SHALL be strictly positive (greater than zero).
    /// This is because the minimum fee is 1.00, which is greater than zero.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeStrictlyPositive(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee must be strictly positive (> 0)
        return fee.Amount > 0;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any transfer amount, the fee and transfer amount SHALL have the same currency.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldHaveSameCurrencyAsTransferAmount(PositiveInt amountCents)
    {
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = _calculator.Calculate(transferAmount);
        
        // Fee currency should match transfer amount currency
        return fee.Currency == transferAmount.Currency;
    }

    #endregion

    #region Property 2: Fee Calculation with Different Configurations

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any valid fee configuration (percentage, min, max where min &lt;= max),
    /// the fee SHALL always be within the configured bounds.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_WithAnyValidConfiguration_ShouldBeWithinBounds(
        PositiveInt amountCents, 
        byte percentageRaw, 
        byte minFeeRaw, 
        byte maxFeeRaw)
    {
        // Generate valid configuration values
        var percentage = (percentageRaw % 10) / 10m + 0.1m; // 0.1% to 1.0%
        var minFee = (minFeeRaw % 10) / 10m + 0.1m; // 0.10 to 1.00
        var maxFee = minFee + (maxFeeRaw % 100) + 1m; // Always greater than minFee
        
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", percentage.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Minimum", minFee.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Maximum", maxFee.ToString(CultureInfo.InvariantCulture) }
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
            
        var calculator = new PercentageFeeCalculator(configuration);
        
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = calculator.Calculate(transferAmount);
        
        // Fee must be within the configured bounds
        return fee.Amount >= minFee && fee.Amount <= maxFee;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any valid fee configuration, the totalAmount invariant SHALL hold:
    /// totalAmount = amount + fee.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TotalAmount_WithAnyValidConfiguration_ShouldEqualAmountPlusFee(
        PositiveInt amountCents, 
        byte percentageRaw, 
        byte minFeeRaw, 
        byte maxFeeRaw)
    {
        // Generate valid configuration values
        var percentage = (percentageRaw % 10) / 10m + 0.1m;
        var minFee = (minFeeRaw % 10) / 10m + 0.1m;
        var maxFee = minFee + (maxFeeRaw % 100) + 1m;
        
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", percentage.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Minimum", minFee.ToString(CultureInfo.InvariantCulture) },
            { "TransferFee:Maximum", maxFee.ToString(CultureInfo.InvariantCulture) }
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
            
        var calculator = new PercentageFeeCalculator(configuration);
        
        // Generate a positive amount from cents
        var amount = amountCents.Get / 100m + 0.01m;
        var transferAmount = Money.Create(amount);
        
        var fee = calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Verify the invariant: totalAmount = amount + fee
        return totalAmount.Amount == transferAmount.Amount + fee.Amount;
    }

    #endregion

    #region Property 2: Monotonicity Properties

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any two transfer amounts where amount1 &lt; amount2, the fee for amount1 
    /// SHALL be less than or equal to the fee for amount2 (monotonically non-decreasing).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_ShouldBeMonotonicallyNonDecreasing(PositiveInt amount1Cents, PositiveInt amount2Cents)
    {
        // Ensure amount1 < amount2
        var smallerAmount = Math.Min(amount1Cents.Get, amount2Cents.Get) / 100m + 0.01m;
        var largerAmount = Math.Max(amount1Cents.Get, amount2Cents.Get) / 100m + 0.02m;
        
        var transferAmount1 = Money.Create(smallerAmount);
        var transferAmount2 = Money.Create(largerAmount);
        
        var fee1 = _calculator.Calculate(transferAmount1);
        var fee2 = _calculator.Calculate(transferAmount2);
        
        // Fee should be monotonically non-decreasing
        return fee1.Amount <= fee2.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For any two transfer amounts where amount1 &lt; amount2, the totalAmount for amount1 
    /// SHALL be less than the totalAmount for amount2 (strictly monotonically increasing).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TotalAmount_ShouldBeStrictlyMonotonicallyIncreasing(PositiveInt amount1Cents, PositiveInt amount2Cents)
    {
        // Ensure amount1 < amount2
        var smallerAmount = Math.Min(amount1Cents.Get, amount2Cents.Get) / 100m + 0.01m;
        var largerAmount = Math.Max(amount1Cents.Get, amount2Cents.Get) / 100m + 0.02m;
        
        var transferAmount1 = Money.Create(smallerAmount);
        var transferAmount2 = Money.Create(largerAmount);
        
        var fee1 = _calculator.Calculate(transferAmount1);
        var fee2 = _calculator.Calculate(transferAmount2);
        
        var totalAmount1 = transferAmount1.Add(fee1);
        var totalAmount2 = transferAmount2.Add(fee2);
        
        // Total amount should be strictly monotonically increasing
        return totalAmount1.Amount < totalAmount2.Amount;
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For the smallest valid transfer amount (0.01), the fee and total amount 
    /// invariants SHALL still hold.
    /// </summary>
    [Fact]
    public void SmallestAmount_ShouldSatisfyAllInvariants()
    {
        // Arrange
        var transferAmount = Money.Create(0.01m);
        
        // Act
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Assert - All invariants should hold
        fee.Amount.Should().BeGreaterThanOrEqualTo(DefaultMinimumFee);
        fee.Amount.Should().BeLessThanOrEqualTo(DefaultMaximumFee);
        totalAmount.Amount.Should().Be(transferAmount.Amount + fee.Amount);
        totalAmount.Amount.Should().BeGreaterThan(transferAmount.Amount);
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// For a very large transfer amount, the fee and total amount invariants SHALL still hold.
    /// </summary>
    [Fact]
    public void LargeAmount_ShouldSatisfyAllInvariants()
    {
        // Arrange
        var transferAmount = Money.Create(1000000m);
        
        // Act
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Assert - All invariants should hold
        fee.Amount.Should().BeGreaterThanOrEqualTo(DefaultMinimumFee);
        fee.Amount.Should().BeLessThanOrEqualTo(DefaultMaximumFee);
        totalAmount.Amount.Should().Be(transferAmount.Amount + fee.Amount);
        totalAmount.Amount.Should().BeGreaterThan(transferAmount.Amount);
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// At the exact boundary where minimum fee applies (amount = 200 with 0.5% = 1.00),
    /// the fee should equal the minimum fee.
    /// </summary>
    [Fact]
    public void AtMinimumFeeBoundary_FeeShouldEqualMinimum()
    {
        // Arrange - 0.5% of 200 = 1.00 (exactly at minimum)
        var transferAmount = Money.Create(200m);
        
        // Act
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Assert
        fee.Amount.Should().Be(DefaultMinimumFee);
        totalAmount.Amount.Should().Be(transferAmount.Amount + fee.Amount);
        totalAmount.Amount.Should().BeGreaterThan(transferAmount.Amount);
    }

    /// <summary>
    /// Feature: transfer-api, Property 2: Fee and Total Amount Calculation Invariant
    /// **Validates: Requirements 1.2, 4.3, 6.3, 6.4**
    /// 
    /// At the exact boundary where maximum fee applies (amount = 10000 with 0.5% = 50.00),
    /// the fee should equal the maximum fee.
    /// </summary>
    [Fact]
    public void AtMaximumFeeBoundary_FeeShouldEqualMaximum()
    {
        // Arrange - 0.5% of 10000 = 50.00 (exactly at maximum)
        var transferAmount = Money.Create(10000m);
        
        // Act
        var fee = _calculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);
        
        // Assert
        fee.Amount.Should().Be(DefaultMaximumFee);
        totalAmount.Amount.Should().Be(transferAmount.Amount + fee.Amount);
        totalAmount.Amount.Should().BeGreaterThan(transferAmount.Amount);
    }

    #endregion
}
