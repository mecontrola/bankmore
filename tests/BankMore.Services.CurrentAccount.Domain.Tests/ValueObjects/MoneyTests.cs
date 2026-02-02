using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.Domain.Tests.ValueObjects;

/// <summary>
/// Unit tests for the Money value object.
/// Tests creation, validation, arithmetic operations, and equality functionality.
/// </summary>
public class MoneyTests
{
    #region Create Tests - Valid Amounts

    [Theory]
    [InlineData(0.01)]
    [InlineData(1.00)]
    [InlineData(100.00)]
    [InlineData(1000.50)]
    [InlineData(999999.99)]
    public void Create_WithPositiveAmount_ShouldReturnMoney(decimal amount)
    {
        // Act
        var money = Money.Create(amount);

        // Assert
        money.Should().NotBeNull();
        money.Amount.Should().Be(amount);
        money.Currency.Should().Be("BRL");
    }

    [Fact]
    public void Create_WithPositiveAmount_ShouldRoundToTwoDecimalPlaces()
    {
        // Arrange
        var amount = 100.456m;

        // Act
        var money = Money.Create(amount);

        // Assert
        money.Amount.Should().Be(100.46m);
    }

    [Fact]
    public void Create_WithCustomCurrency_ShouldUseThatCurrency()
    {
        // Arrange
        var amount = 100.00m;
        var currency = "USD";

        // Act
        var money = Money.Create(amount, currency);

        // Assert
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Create_WithDefaultCurrency_ShouldUseBRL()
    {
        // Act
        var money = Money.Create(100.00m);

        // Assert
        money.Currency.Should().Be("BRL");
    }

    #endregion

    #region Create Tests - Invalid Amounts

    [Fact]
    public void Create_WithZeroAmount_ShouldThrowDomainException()
    {
        // Act
        var act = () => Money.Create(0);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Amount must be positive")
            .Where(e => e.ErrorType == "INVALID_AMOUNT");
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-1.00)]
    [InlineData(-100.00)]
    [InlineData(-999999.99)]
    public void Create_WithNegativeAmount_ShouldThrowDomainException(decimal amount)
    {
        // Act
        var act = () => Money.Create(amount);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Amount must be positive")
            .Where(e => e.ErrorType == "INVALID_AMOUNT");
    }

    #endregion

    #region Zero Factory Method Tests

    [Fact]
    public void Zero_ShouldReturnMoneyWithZeroAmount()
    {
        // Act
        var money = Money.Zero();

        // Assert
        money.Should().NotBeNull();
        money.Amount.Should().Be(0);
    }

    [Fact]
    public void Zero_ShouldUseDefaultCurrency()
    {
        // Act
        var money = Money.Zero();

        // Assert
        money.Currency.Should().Be("BRL");
    }

    [Fact]
    public void Zero_WithCustomCurrency_ShouldUseThatCurrency()
    {
        // Act
        var money = Money.Zero("USD");

        // Assert
        money.Currency.Should().Be("USD");
        money.Amount.Should().Be(0);
    }

    [Fact]
    public void Zero_MultipleCalls_ShouldReturnEqualInstances()
    {
        // Act
        var money1 = Money.Zero();
        var money2 = Money.Zero();

        // Assert
        money1.Should().Be(money2);
    }

    #endregion

    #region Add Tests

    [Theory]
    [InlineData(100.00, 50.00, 150.00)]
    [InlineData(0.01, 0.01, 0.02)]
    [InlineData(999.99, 0.01, 1000.00)]
    [InlineData(100.50, 200.75, 301.25)]
    public void Add_WithValidAmounts_ShouldReturnCorrectSum(decimal amount1, decimal amount2, decimal expectedSum)
    {
        // Arrange
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Amount.Should().Be(expectedSum);
    }

    [Fact]
    public void Add_WithZero_ShouldReturnSameAmount()
    {
        // Arrange
        var money = Money.Create(100.00m);
        var zero = Money.Zero();

        // Act
        var result = money.Add(zero);

        // Assert
        result.Amount.Should().Be(100.00m);
    }

    [Fact]
    public void Add_ShouldPreserveCurrency()
    {
        // Arrange
        var money1 = Money.Create(100.00m, "USD");
        var money2 = Money.Create(50.00m, "USD");

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Add_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var money1 = Money.Create(100.00m, "BRL");
        var money2 = Money.Create(50.00m, "USD");

        // Act
        var act = () => money1.Add(money2);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot add money with different currencies: BRL and USD");
    }

    [Fact]
    public void Add_WithNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        var money = Money.Create(100.00m);

        // Act
        var act = () => money.Add(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Add_ShouldRoundResultToTwoDecimalPlaces()
    {
        // Arrange
        var money1 = Money.Create(100.111m); // Rounds to 100.11
        var money2 = Money.Create(100.119m); // Rounds to 100.12

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Amount.Should().Be(200.23m);
    }

    #endregion

    #region Subtract Tests

    [Theory]
    [InlineData(100.00, 50.00, 50.00)]
    [InlineData(100.00, 100.00, 0.00)]
    [InlineData(1000.00, 0.01, 999.99)]
    [InlineData(200.75, 100.50, 100.25)]
    public void Subtract_WithValidAmounts_ShouldReturnCorrectDifference(decimal amount1, decimal amount2, decimal expectedDifference)
    {
        // Arrange
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Amount.Should().Be(expectedDifference);
    }

    [Fact]
    public void Subtract_WithZero_ShouldReturnSameAmount()
    {
        // Arrange
        var money = Money.Create(100.00m);
        var zero = Money.Zero();

        // Act
        var result = money.Subtract(zero);

        // Assert
        result.Amount.Should().Be(100.00m);
    }

    [Fact]
    public void Subtract_ShouldPreserveCurrency()
    {
        // Arrange
        var money1 = Money.Create(100.00m, "USD");
        var money2 = Money.Create(50.00m, "USD");

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Subtract_WhenResultWouldBeNegative_ShouldThrowDomainException()
    {
        // Arrange
        var money1 = Money.Create(50.00m);
        var money2 = Money.Create(100.00m);

        // Act
        var act = () => money1.Subtract(money2);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Subtraction would result in negative amount")
            .Where(e => e.ErrorType == "INVALID_AMOUNT");
    }

    [Fact]
    public void Subtract_WithDifferentCurrencies_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var money1 = Money.Create(100.00m, "BRL");
        var money2 = Money.Create(50.00m, "USD");

        // Act
        var act = () => money1.Subtract(money2);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot subtract money with different currencies: BRL and USD");
    }

    [Fact]
    public void Subtract_WithNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        var money = Money.Create(100.00m);

        // Act
        var act = () => money.Subtract(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Subtract_ShouldRoundResultToTwoDecimalPlaces()
    {
        // Arrange
        var money1 = Money.Create(200.119m); // Rounds to 200.12
        var money2 = Money.Create(100.111m); // Rounds to 100.11

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Amount.Should().Be(100.01m);
    }

    #endregion

    #region Equality Tests

    [Fact]
    public void Equals_WithSameAmountAndCurrency_ShouldReturnTrue()
    {
        // Arrange
        var money1 = Money.Create(100.00m);
        var money2 = Money.Create(100.00m);

        // Act & Assert
        money1.Should().Be(money2);
        (money1 == money2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentAmount_ShouldReturnFalse()
    {
        // Arrange
        var money1 = Money.Create(100.00m);
        var money2 = Money.Create(200.00m);

        // Act & Assert
        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentCurrency_ShouldReturnFalse()
    {
        // Arrange
        var money1 = Money.Create(100.00m, "BRL");
        var money2 = Money.Create(100.00m, "USD");

        // Act & Assert
        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var money = Money.Create(100.00m);

        // Act & Assert
        money.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameAmountAndCurrency_ShouldReturnSameHashCode()
    {
        // Arrange
        var money1 = Money.Create(100.00m);
        var money2 = Money.Create(100.00m);

        // Act & Assert
        money1.GetHashCode().Should().Be(money2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentAmount_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var money1 = Money.Create(100.00m);
        var money2 = Money.Create(200.00m);

        // Act & Assert
        money1.GetHashCode().Should().NotBe(money2.GetHashCode());
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var money = Money.Create(1234.56m);

        // Act
        var result = money.ToString();

        // Assert
        result.Should().StartWith("BRL");
        result.Should().Contain("1");
        result.Should().Contain("234");
        result.Should().Contain("56");
    }

    [Fact]
    public void ToString_WithCustomCurrency_ShouldIncludeCurrency()
    {
        // Arrange
        var money = Money.Create(100.00m, "USD");

        // Act
        var result = money.ToString();

        // Assert
        result.Should().StartWith("USD");
    }

    [Fact]
    public void ToString_ForZero_ShouldReturnFormattedZero()
    {
        // Arrange
        var money = Money.Zero();

        // Act
        var result = money.ToString();

        // Assert
        result.Should().StartWith("BRL");
        result.Should().Contain("0");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Create_WithSmallestPositiveAmount_ShouldSucceed()
    {
        // Arrange
        var amount = 0.01m;

        // Act
        var money = Money.Create(amount);

        // Assert
        money.Amount.Should().Be(0.01m);
    }

    [Fact]
    public void Create_WithLargeAmount_ShouldSucceed()
    {
        // Arrange
        var amount = 999999999.99m;

        // Act
        var money = Money.Create(amount);

        // Assert
        money.Amount.Should().Be(999999999.99m);
    }

    [Fact]
    public void Add_ZeroToZero_ShouldReturnZero()
    {
        // Arrange
        var zero1 = Money.Zero();
        var zero2 = Money.Zero();

        // Act
        var result = zero1.Add(zero2);

        // Assert
        result.Amount.Should().Be(0);
    }

    [Fact]
    public void Subtract_ZeroFromAmount_ShouldReturnSameAmount()
    {
        // Arrange
        var money = Money.Create(100.00m);
        var zero = Money.Zero();

        // Act
        var result = money.Subtract(zero);

        // Assert
        result.Amount.Should().Be(100.00m);
    }

    [Fact]
    public void Subtract_AmountFromItself_ShouldReturnZero()
    {
        // Arrange
        var money1 = Money.Create(100.00m);
        var money2 = Money.Create(100.00m);

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Amount.Should().Be(0);
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void Add_ShouldNotModifyOriginalMoney()
    {
        // Arrange
        var original = Money.Create(100.00m);
        var toAdd = Money.Create(50.00m);

        // Act
        var result = original.Add(toAdd);

        // Assert
        original.Amount.Should().Be(100.00m);
        result.Amount.Should().Be(150.00m);
    }

    [Fact]
    public void Subtract_ShouldNotModifyOriginalMoney()
    {
        // Arrange
        var original = Money.Create(100.00m);
        var toSubtract = Money.Create(50.00m);

        // Act
        var result = original.Subtract(toSubtract);

        // Assert
        original.Amount.Should().Be(100.00m);
        result.Amount.Should().Be(50.00m);
    }

    #endregion
}
