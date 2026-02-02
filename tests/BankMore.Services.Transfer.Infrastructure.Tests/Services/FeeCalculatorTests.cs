using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Services.Transfer.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace BankMore.Services.Transfer.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for PercentageFeeCalculator.
/// Tests fee calculation with configurable percentage, minimum and maximum bounds.
/// </summary>
/// <remarks>
/// Requirements: 6.1 - Calculate a transfer fee based on the transfer amount
/// </remarks>
public class FeeCalculatorTests
{
    private readonly IConfiguration _defaultConfiguration;

    public FeeCalculatorTests()
    {
        // Default configuration: 0.5% fee, min 1.00, max 50.00
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", "0.5" },
            { "TransferFee:Minimum", "1.00" },
            { "TransferFee:Maximum", "50.00" }
        };

        _defaultConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
    }

    #region Basic Fee Calculation Tests

    /// <summary>
    /// Tests that fee is calculated as percentage of transfer amount.
    /// Requirements: 6.1 - Calculate fee based on transfer amount
    /// </summary>
    [Fact]
    public void Calculate_WithStandardAmount_ShouldReturnPercentageFee()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(1000m); // 0.5% of 1000 = 5.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(5.00m);
        fee.Currency.Should().Be("BRL");
    }

    /// <summary>
    /// Tests that fee is calculated correctly for various amounts.
    /// Requirements: 6.1 - Calculate fee based on transfer amount
    /// </summary>
    [Theory]
    [InlineData(200, 1.00)]   // 0.5% of 200 = 1.00
    [InlineData(500, 2.50)]   // 0.5% of 500 = 2.50
    [InlineData(2000, 10.00)] // 0.5% of 2000 = 10.00
    [InlineData(5000, 25.00)] // 0.5% of 5000 = 25.00
    public void Calculate_WithVariousAmounts_ShouldReturnCorrectFee(decimal amount, decimal expectedFee)
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(amount);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(expectedFee);
    }

    #endregion

    #region Minimum Fee Tests

    /// <summary>
    /// Tests that minimum fee is applied when calculated fee is below minimum.
    /// Requirements: 6.1 - Fee calculation with minimum bounds
    /// </summary>
    [Fact]
    public void Calculate_WhenCalculatedFeeBelowMinimum_ShouldReturnMinimumFee()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(100m); // 0.5% of 100 = 0.50, but min is 1.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(1.00m);
    }

    /// <summary>
    /// Tests that minimum fee is applied for very small amounts.
    /// Requirements: 6.1 - Fee calculation with minimum bounds
    /// </summary>
    [Theory]
    [InlineData(10)]   // 0.5% of 10 = 0.05, min = 1.00
    [InlineData(50)]   // 0.5% of 50 = 0.25, min = 1.00
    [InlineData(150)]  // 0.5% of 150 = 0.75, min = 1.00
    [InlineData(199)]  // 0.5% of 199 = 0.995, min = 1.00
    public void Calculate_WithSmallAmounts_ShouldReturnMinimumFee(decimal amount)
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(amount);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(1.00m);
    }

    #endregion

    #region Maximum Fee Tests

    /// <summary>
    /// Tests that maximum fee is applied when calculated fee exceeds maximum.
    /// Requirements: 6.1 - Fee calculation with maximum bounds
    /// </summary>
    [Fact]
    public void Calculate_WhenCalculatedFeeAboveMaximum_ShouldReturnMaximumFee()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(15000m); // 0.5% of 15000 = 75.00, but max is 50.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(50.00m);
    }

    /// <summary>
    /// Tests that maximum fee is applied for very large amounts.
    /// Requirements: 6.1 - Fee calculation with maximum bounds
    /// </summary>
    [Theory]
    [InlineData(10001)]  // 0.5% of 10001 = 50.005, max = 50.00
    [InlineData(20000)]  // 0.5% of 20000 = 100.00, max = 50.00
    [InlineData(100000)] // 0.5% of 100000 = 500.00, max = 50.00
    public void Calculate_WithLargeAmounts_ShouldReturnMaximumFee(decimal amount)
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(amount);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(50.00m);
    }

    #endregion

    #region Rounding Tests

    /// <summary>
    /// Tests that fee is rounded to 2 decimal places.
    /// Requirements: 6.1 - Round fee to 2 decimal places
    /// </summary>
    [Fact]
    public void Calculate_ShouldRoundFeeToTwoDecimalPlaces()
    {
        // Arrange
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", "0.33" }, // 0.33% to create non-round results
            { "TransferFee:Minimum", "0.01" },
            { "TransferFee:Maximum", "1000.00" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var calculator = new PercentageFeeCalculator(configuration);
        var transferAmount = Money.Create(1000m); // 0.33% of 1000 = 3.30

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(3.30m);
        // Verify it's exactly 2 decimal places
        (fee.Amount * 100 % 1).Should().Be(0);
    }

    /// <summary>
    /// Tests rounding behavior with amounts that produce many decimal places.
    /// Requirements: 6.1 - Round fee to 2 decimal places
    /// </summary>
    [Theory]
    [InlineData(333.33, 1.67)]  // 0.5% of 333.33 = 1.66665, rounds to 1.67
    [InlineData(666.66, 3.33)]  // 0.5% of 666.66 = 3.3333, rounds to 3.33
    public void Calculate_WithDecimalAmounts_ShouldRoundCorrectly(decimal amount, decimal expectedFee)
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(amount);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(expectedFee);
    }

    #endregion

    #region Configuration Tests

    /// <summary>
    /// Tests that default values are used when configuration is missing.
    /// Requirements: 6.1 - Configurable fee settings with defaults
    /// </summary>
    [Fact]
    public void Calculate_WithMissingConfiguration_ShouldUseDefaults()
    {
        // Arrange
        var emptyConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var calculator = new PercentageFeeCalculator(emptyConfig);
        var transferAmount = Money.Create(1000m); // Default 0.5% of 1000 = 5.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(5.00m); // Default percentage is 0.5%
    }

    /// <summary>
    /// Tests that custom percentage can be configured.
    /// Requirements: 6.1 - Configurable fee percentage
    /// </summary>
    [Fact]
    public void Calculate_WithCustomPercentage_ShouldUseConfiguredValue()
    {
        // Arrange
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", "1.0" }, // 1% fee
            { "TransferFee:Minimum", "1.00" },
            { "TransferFee:Maximum", "100.00" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var calculator = new PercentageFeeCalculator(configuration);
        var transferAmount = Money.Create(1000m); // 1% of 1000 = 10.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(10.00m);
    }

    /// <summary>
    /// Tests that custom minimum fee can be configured.
    /// Requirements: 6.1 - Configurable minimum fee
    /// </summary>
    [Fact]
    public void Calculate_WithCustomMinimum_ShouldUseConfiguredValue()
    {
        // Arrange
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", "0.5" },
            { "TransferFee:Minimum", "5.00" }, // Higher minimum
            { "TransferFee:Maximum", "50.00" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var calculator = new PercentageFeeCalculator(configuration);
        var transferAmount = Money.Create(500m); // 0.5% of 500 = 2.50, but min is 5.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(5.00m);
    }

    /// <summary>
    /// Tests that custom maximum fee can be configured.
    /// Requirements: 6.1 - Configurable maximum fee
    /// </summary>
    [Fact]
    public void Calculate_WithCustomMaximum_ShouldUseConfiguredValue()
    {
        // Arrange
        var configData = new Dictionary<string, string?>
        {
            { "TransferFee:Percentage", "0.5" },
            { "TransferFee:Minimum", "1.00" },
            { "TransferFee:Maximum", "25.00" } // Lower maximum
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var calculator = new PercentageFeeCalculator(configuration);
        var transferAmount = Money.Create(10000m); // 0.5% of 10000 = 50.00, but max is 25.00

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(25.00m);
    }

    #endregion

    #region Edge Case Tests

    /// <summary>
    /// Tests fee calculation at the exact boundary where minimum applies.
    /// Requirements: 6.1 - Fee calculation with bounds
    /// </summary>
    [Fact]
    public void Calculate_AtMinimumBoundary_ShouldReturnMinimumFee()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        // 0.5% of 200 = 1.00 (exactly at minimum)
        var transferAmount = Money.Create(200m);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(1.00m);
    }

    /// <summary>
    /// Tests fee calculation at the exact boundary where maximum applies.
    /// Requirements: 6.1 - Fee calculation with bounds
    /// </summary>
    [Fact]
    public void Calculate_AtMaximumBoundary_ShouldReturnMaximumFee()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        // 0.5% of 10000 = 50.00 (exactly at maximum)
        var transferAmount = Money.Create(10000m);

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Amount.Should().Be(50.00m);
    }

    /// <summary>
    /// Tests that fee currency matches transfer amount currency.
    /// Requirements: 6.1 - Fee should be in same currency as transfer
    /// </summary>
    [Fact]
    public void Calculate_ShouldReturnFeeInSameCurrency()
    {
        // Arrange
        var calculator = new PercentageFeeCalculator(_defaultConfiguration);
        var transferAmount = Money.Create(1000m, "BRL");

        // Act
        var fee = calculator.Calculate(transferAmount);

        // Assert
        fee.Currency.Should().Be("BRL");
    }

    #endregion
}
