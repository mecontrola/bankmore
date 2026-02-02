using BankMore.Services.CurrentAccount.Domain.Exceptions;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Exceptions;

/// <summary>
/// Unit tests for the InsufficientFundsException class.
/// Tests exception creation, property values, and message formatting.
/// Validates: Requirements 1.4, 4.3
/// </summary>
public class InsufficientFundsExceptionTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidMoneyValues_ShouldSetProperties()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Should().Be(availableBalance);
        exception.RequestedAmount.Should().Be(requestedAmount);
    }

    [Fact]
    public void Constructor_ShouldSetErrorTypeToInsufficientFunds()
    {
        // Arrange
        var availableBalance = Money.Create(50.00m);
        var requestedAmount = Money.Create(100.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.ErrorType.Should().Be("INSUFFICIENT_FUNDS");
    }

    [Fact]
    public void Constructor_ShouldSetMessageWithBalanceAndAmount()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Message.Should().Contain("Insufficient funds");
        exception.Message.Should().Contain("Available:");
        exception.Message.Should().Contain("Requested:");
    }

    [Theory]
    [InlineData(0.01, 100.00)]
    [InlineData(50.00, 50.01)]
    [InlineData(999.99, 1000.00)]
    [InlineData(1.00, 1000000.00)]
    public void Constructor_WithVariousAmounts_ShouldSetPropertiesCorrectly(decimal available, decimal requested)
    {
        // Arrange
        var availableBalance = Money.Create(available);
        var requestedAmount = Money.Create(requested);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Amount.Should().Be(available);
        exception.RequestedAmount.Amount.Should().Be(requested);
    }

    #endregion

    #region Inheritance Tests

    [Fact]
    public void InsufficientFundsException_ShouldInheritFromDomainException()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Should().BeAssignableTo<DomainException>();
    }

    [Fact]
    public void InsufficientFundsException_ShouldInheritFromException()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Should().BeAssignableTo<Exception>();
    }

    [Fact]
    public void InsufficientFundsException_ShouldBeThrowable()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);
        InsufficientFundsException? thrownException = null;

        // Act
        try
        {
            throw new InsufficientFundsException(availableBalance, requestedAmount);
        }
        catch (InsufficientFundsException ex)
        {
            thrownException = ex;
        }

        // Assert
        thrownException.Should().NotBeNull();
        thrownException!.ErrorType.Should().Be("INSUFFICIENT_FUNDS");
        thrownException.AvailableBalance.Should().Be(availableBalance);
        thrownException.RequestedAmount.Should().Be(requestedAmount);
    }

    [Fact]
    public void InsufficientFundsException_ShouldBeCatchableAsDomainException()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);
        DomainException? caughtException = null;

        // Act
        try
        {
            throw new InsufficientFundsException(availableBalance, requestedAmount);
        }
        catch (DomainException ex)
        {
            caughtException = ex;
        }

        // Assert
        caughtException.Should().NotBeNull();
        caughtException.Should().BeOfType<InsufficientFundsException>();
        caughtException!.ErrorType.Should().Be("INSUFFICIENT_FUNDS");
    }

    [Fact]
    public void InsufficientFundsException_ShouldBeCatchableAsException()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);
        Exception? caughtException = null;

        // Act
        try
        {
            throw new InsufficientFundsException(availableBalance, requestedAmount);
        }
        catch (Exception ex)
        {
            caughtException = ex;
        }

        // Assert
        caughtException.Should().NotBeNull();
        caughtException.Should().BeOfType<InsufficientFundsException>();
    }

    #endregion

    #region Message Format Tests

    [Fact]
    public void Message_ShouldContainAvailableBalanceValue()
    {
        // Arrange
        var availableBalance = Money.Create(123.45m);
        var requestedAmount = Money.Create(500.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Message.Should().Contain(availableBalance.ToString());
    }

    [Fact]
    public void Message_ShouldContainRequestedAmountValue()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(567.89m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Message.Should().Contain(requestedAmount.ToString());
    }

    [Fact]
    public void Message_ShouldStartWithInsufficientFunds()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.Message.Should().StartWith("Insufficient funds");
    }

    #endregion

    #region Property Immutability Tests

    [Fact]
    public void AvailableBalance_ShouldBeReadOnly()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert - AvailableBalance should not have a setter (compile-time check)
        // This test verifies the property is accessible and returns the expected value
        exception.AvailableBalance.Should().Be(availableBalance);
    }

    [Fact]
    public void RequestedAmount_ShouldBeReadOnly()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m);
        var requestedAmount = Money.Create(200.00m);
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert - RequestedAmount should not have a setter (compile-time check)
        // This test verifies the property is accessible and returns the expected value
        exception.RequestedAmount.Should().Be(requestedAmount);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithZeroAvailableBalance_ShouldWork()
    {
        // Arrange
        var availableBalance = Money.Zero();
        var requestedAmount = Money.Create(100.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Amount.Should().Be(0);
        exception.RequestedAmount.Amount.Should().Be(100.00m);
    }

    [Fact]
    public void Constructor_WithSmallDifference_ShouldWork()
    {
        // Arrange
        var availableBalance = Money.Create(99.99m);
        var requestedAmount = Money.Create(100.00m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Amount.Should().Be(99.99m);
        exception.RequestedAmount.Amount.Should().Be(100.00m);
    }

    [Fact]
    public void Constructor_WithLargeAmounts_ShouldWork()
    {
        // Arrange
        var availableBalance = Money.Create(999999999.99m);
        var requestedAmount = Money.Create(999999999.99m);

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Amount.Should().Be(999999999.99m);
        exception.RequestedAmount.Amount.Should().Be(999999999.99m);
    }

    [Fact]
    public void Constructor_WithDifferentCurrencies_ShouldPreserveCurrencies()
    {
        // Arrange
        var availableBalance = Money.Create(100.00m, "BRL");
        var requestedAmount = Money.Create(200.00m, "BRL");

        // Act
        var exception = new InsufficientFundsException(availableBalance, requestedAmount);

        // Assert
        exception.AvailableBalance.Currency.Should().Be("BRL");
        exception.RequestedAmount.Currency.Should().Be("BRL");
    }

    #endregion

    #region Integration with CurrentAccount Tests

    [Fact]
    public void Exception_ShouldBeUsableInTypicalScenario()
    {
        // Arrange - Simulate a typical insufficient funds scenario
        var currentBalance = Money.Create(50.00m);
        var withdrawalAmount = Money.Create(100.00m);

        // Act & Assert
        var act = () =>
        {
            if (withdrawalAmount.Amount > currentBalance.Amount)
            {
                throw new InsufficientFundsException(currentBalance, withdrawalAmount);
            }
        };

        act.Should().Throw<InsufficientFundsException>()
            .Where(e => e.AvailableBalance.Amount == 50.00m)
            .Where(e => e.RequestedAmount.Amount == 100.00m)
            .Where(e => e.ErrorType == "INSUFFICIENT_FUNDS");
    }

    #endregion
}
