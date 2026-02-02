using BankMore.Services.Fee.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Xunit;

namespace BankMore.Services.Fee.Domain.Tests.ValueObjects;

/// <summary>
/// Property-based tests for Money value object.
/// </summary>
public class MoneyPropertyTests
{
    /// <summary>
    /// Money should round to 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Money_Create_ShouldRoundToTwoDecimalPlaces(decimal amount)
    {
        if (amount < 0)
            return true; // Skip negative amounts

        var money = Money.Create(amount);
        var decimalPlaces = BitConverter.GetBytes(decimal.GetBits(money.Amount)[3])[2];

        return decimalPlaces <= 2;
    }

    /// <summary>
    /// Money should preserve positive amounts.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Money_Create_ShouldPreservePositiveAmounts(PositiveInt amountCents)
    {
        var amount = amountCents.Get / 100m;
        var money = Money.Create(amount);

        return money.Amount == Math.Round(amount, 2);
    }

    /// <summary>
    /// Money should default to BRL currency.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Money_Create_ShouldDefaultToBRL(PositiveInt amountCents)
    {
        var amount = amountCents.Get / 100m;
        var money = Money.Create(amount);

        return money.Currency == "BRL";
    }

    /// <summary>
    /// Money with negative amount should throw.
    /// </summary>
    [Fact]
    public void Money_Create_WithNegativeAmount_ShouldThrow()
    {
        var act = () => Money.Create(-10m);

        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_VALUE");
    }

    /// <summary>
    /// Money Zero should return zero amount.
    /// </summary>
    [Fact]
    public void Money_Zero_ShouldReturnZeroAmount()
    {
        var money = Money.Zero();

        money.Amount.Should().Be(0);
        money.Currency.Should().Be("BRL");
    }

    /// <summary>
    /// Money with custom currency should preserve it.
    /// </summary>
    [Fact]
    public void Money_Create_WithCustomCurrency_ShouldPreserveIt()
    {
        var money = Money.Create(100m, "USD");

        money.Currency.Should().Be("USD");
    }
}
