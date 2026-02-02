using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Domain.Tests.ValueObjects;

/// <summary>
/// Feature: bankmore-foundation, Property 13: Money Value Object Validation
/// **Validates: Requirements 3.7**
/// 
/// Property 13: Money Value Object Validation
/// - Money.Create with negative amount throws DomainException
/// - Money.Zero returns Money with Amount = 0
/// - Money.Add(a, b).Amount = a.Amount + b.Amount
/// - Money.Subtract(a, b).Amount = a.Amount - b.Amount (when a >= b)
/// - Money.Subtract throws when result would be negative
/// </summary>
public class MoneyPropertyTests
{
    #region Property Tests - Create with Negative Amount

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any decimal value &lt;= 0, Money.Create() should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNonPositiveAmount_ShouldThrowDomainException(int rawValue)
    {
        // Generate a non-positive decimal from the raw value
        var amount = -Math.Abs(rawValue / 100m);
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_AMOUNT" &&
                   ex.Message.Contains("positive");
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any strictly negative decimal value, Money.Create() should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNegativeAmount_ShouldThrowDomainException(byte d1, byte d2, byte d3)
    {
        // Generate a negative amount from bytes
        var amount = -((d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + 0.01m);
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_AMOUNT";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Money.Create(0) should throw a DomainException.
    /// </summary>
    [Fact]
    public void Create_WithZeroAmount_ShouldThrowDomainException()
    {
        // Act
        var act = () => Money.Create(0);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_AMOUNT");
    }

    #endregion

    #region Property Tests - Create with Positive Amount

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any positive decimal value, Money.Create() should succeed and the Amount property
    /// should equal the input rounded to 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithPositiveAmount_ShouldSucceedWithRoundedValue(byte d1, byte d2, byte d3)
    {
        // Generate a positive amount from bytes (ensure it's positive)
        var rawAmount = (d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + 0.01m;
        var expectedRounded = Math.Round(rawAmount, 2);
        
        var money = Money.Create(rawAmount);
        
        return money.Amount == expectedRounded;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any positive decimal value, Money.Create() should return a Money instance
    /// with the default currency "BRL".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithPositiveAmount_ShouldUseDefaultCurrency(int rawValue)
    {
        // Generate a positive amount
        var amount = Math.Abs(rawValue % 1000000) / 100m + 0.01m;
        
        var money = Money.Create(amount);
        
        return money.Currency == "BRL";
    }

    #endregion

    #region Property Tests - Money.Zero

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Money.Zero() should always return a Money instance with Amount = 0.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Zero_ShouldAlwaysReturnMoneyWithZeroAmount(int seed)
    {
        // Call Zero multiple times to verify consistency
        var money = Money.Zero();
        
        return money.Amount == 0;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Money.Zero() should return a Money instance with the default currency "BRL".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Zero_ShouldUseDefaultCurrency(int seed)
    {
        var money = Money.Zero();
        
        return money.Currency == "BRL";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Money.Zero() with a custom currency should return Money with Amount = 0 and that currency.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool Zero_WithCustomCurrency_ShouldReturnZeroWithThatCurrency(byte currencyIndex)
    {
        var currencies = new[] { "BRL", "USD", "EUR", "GBP", "JPY" };
        var currency = currencies[currencyIndex % currencies.Length];
        
        var money = Money.Zero(currency);
        
        return money.Amount == 0 && money.Currency == currency;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Multiple calls to Money.Zero() should return equal Money instances.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Zero_MultipleCalls_ShouldReturnEqualInstances(int seed)
    {
        var zero1 = Money.Zero();
        var zero2 = Money.Zero();
        
        return zero1.Equals(zero2) && zero1.Amount == zero2.Amount;
    }

    #endregion

    #region Property Tests - Add Operation

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any two Money values a and b with the same currency,
    /// a.Add(b).Amount should equal a.Amount + b.Amount (rounded to 2 decimal places).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldReturnSumOfAmounts(byte d1, byte d2, byte d3, byte d4)
    {
        // Generate two positive amounts
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var result = money1.Add(money2);
        var expectedSum = Math.Round(money1.Amount + money2.Amount, 2);
        
        return result.Amount == expectedSum;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Adding Money.Zero() to any Money value should return the same amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_WithZero_ShouldReturnSameAmount(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var money = Money.Create(amount);
        var zero = Money.Zero();
        
        var result = money.Add(zero);
        
        return result.Amount == money.Amount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Addition should be commutative: a.Add(b).Amount == b.Add(a).Amount
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldBeCommutative(byte d1, byte d2, byte d3, byte d4)
    {
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var result1 = money1.Add(money2);
        var result2 = money2.Add(money1);
        
        return result1.Amount == result2.Amount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Addition should preserve the currency of the operands.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldPreserveCurrency(byte d1, byte d2, byte d3, byte d4, byte currencyIndex)
    {
        var currencies = new[] { "BRL", "USD", "EUR" };
        var currency = currencies[currencyIndex % currencies.Length];
        
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1, currency);
        var money2 = Money.Create(amount2, currency);
        
        var result = money1.Add(money2);
        
        return result.Currency == currency;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Adding two Money.Zero() values should return Money with Amount = 0.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool Add_ZeroToZero_ShouldReturnZero(int seed)
    {
        var zero1 = Money.Zero();
        var zero2 = Money.Zero();
        
        var result = zero1.Add(zero2);
        
        return result.Amount == 0;
    }

    #endregion

    #region Property Tests - Subtract Operation (when a >= b)

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any two Money values a and b where a.Amount >= b.Amount,
    /// a.Subtract(b).Amount should equal a.Amount - b.Amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_WhenFirstGreaterOrEqual_ShouldReturnDifference(byte d1, byte d2, byte d3, byte d4)
    {
        // Generate two amounts where first is always >= second
        var baseAmount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var subtractAmount = (d3 % 50) + (d4 % 10) / 10m; // Smaller range to ensure a >= b
        
        // Ensure first amount is greater or equal
        var amount1 = baseAmount + subtractAmount;
        var amount2 = subtractAmount > 0 ? subtractAmount : 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var result = money1.Subtract(money2);
        var expectedDifference = Math.Round(money1.Amount - money2.Amount, 2);
        
        return result.Amount == expectedDifference;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Subtracting Money.Zero() from any Money value should return the same amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_Zero_ShouldReturnSameAmount(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var money = Money.Create(amount);
        var zero = Money.Zero();
        
        var result = money.Subtract(zero);
        
        return result.Amount == money.Amount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Subtracting a Money value from itself should return zero.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_SameAmount_ShouldReturnZero(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var money1 = Money.Create(amount);
        var money2 = Money.Create(amount);
        
        var result = money1.Subtract(money2);
        
        return result.Amount == 0;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Subtraction should preserve the currency of the operands.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_ShouldPreserveCurrency(byte d1, byte d2, byte currencyIndex)
    {
        var currencies = new[] { "BRL", "USD", "EUR" };
        var currency = currencies[currencyIndex % currencies.Length];
        
        var amount1 = (d1 % 100) + 50.01m; // Ensure first is larger
        var amount2 = (d2 % 50) + 0.01m;
        
        var money1 = Money.Create(amount1, currency);
        var money2 = Money.Create(amount2, currency);
        
        var result = money1.Subtract(money2);
        
        return result.Currency == currency;
    }

    #endregion

    #region Property Tests - Subtract Throws When Result Would Be Negative

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any two Money values a and b where a.Amount &lt; b.Amount,
    /// a.Subtract(b) should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_WhenResultWouldBeNegative_ShouldThrowDomainException(byte d1, byte d2, byte d3, byte d4)
    {
        // Generate two amounts where first is always < second
        var smallerAmount = (d1 % 50) + (d2 % 10) / 10m + 0.01m;
        var largerAmount = smallerAmount + (d3 % 50) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(smallerAmount);
        var money2 = Money.Create(largerAmount);
        
        try
        {
            money1.Subtract(money2);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_AMOUNT" &&
                   ex.Message.Contains("negative");
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Subtracting any positive amount from Money.Zero() should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_FromZero_ShouldThrowDomainException(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var zero = Money.Zero();
        var money = Money.Create(amount);
        
        try
        {
            zero.Subtract(money);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_AMOUNT";
        }
    }

    #endregion

    #region Property Tests - Arithmetic Consistency

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// For any Money value a, a.Add(b).Subtract(b) should equal a (when b is positive).
    /// This verifies the inverse relationship between Add and Subtract.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AddThenSubtract_ShouldReturnOriginalAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var afterAdd = money1.Add(money2);
        var afterSubtract = afterAdd.Subtract(money2);
        
        return afterSubtract.Amount == money1.Amount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Addition should be associative: (a + b) + c == a + (b + c)
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldBeAssociative(byte d1, byte d2, byte d3, byte d4, byte d5, byte d6)
    {
        var amount1 = (d1 % 50) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 50) + (d4 % 10) / 10m + 0.01m;
        var amount3 = (d5 % 50) + (d6 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        var money3 = Money.Create(amount3);
        
        // (a + b) + c
        var result1 = money1.Add(money2).Add(money3);
        
        // a + (b + c)
        var result2 = money1.Add(money2.Add(money3));
        
        return result1.Amount == result2.Amount;
    }

    #endregion

    #region Property Tests - Immutability

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Add operation should not modify the original Money instances.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldNotModifyOriginalInstances(byte d1, byte d2, byte d3, byte d4)
    {
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var originalAmount1 = money1.Amount;
        var originalAmount2 = money2.Amount;
        
        _ = money1.Add(money2);
        
        return money1.Amount == originalAmount1 && money2.Amount == originalAmount2;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Subtract operation should not modify the original Money instances.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_ShouldNotModifyOriginalInstances(byte d1, byte d2, byte d3, byte d4)
    {
        // Ensure first amount is larger
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 50.01m;
        var amount2 = (d3 % 50) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var originalAmount1 = money1.Amount;
        var originalAmount2 = money2.Amount;
        
        _ = money1.Subtract(money2);
        
        return money1.Amount == originalAmount1 && money2.Amount == originalAmount2;
    }

    #endregion

    #region Property Tests - Rounding Behavior

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Money.Create should round amounts to exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldRoundToTwoDecimalPlaces(int rawValue)
    {
        // Generate an amount with more than 2 decimal places
        var amount = Math.Abs(rawValue % 1000000) / 1000m + 0.001m;
        var expectedRounded = Math.Round(amount, 2);
        
        var money = Money.Create(amount);
        
        // Verify the amount has at most 2 decimal places
        var decimalPlaces = BitConverter.GetBytes(decimal.GetBits(money.Amount)[3])[2];
        
        return money.Amount == expectedRounded && decimalPlaces <= 2;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Add operation should round the result to 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Add_ShouldRoundResultToTwoDecimalPlaces(byte d1, byte d2, byte d3, byte d4)
    {
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var result = money1.Add(money2);
        
        // Verify the result has at most 2 decimal places
        var decimalPlaces = BitConverter.GetBytes(decimal.GetBits(result.Amount)[3])[2];
        
        return decimalPlaces <= 2;
    }

    #endregion

    #region Property Tests - Value Object Equality

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Two Money instances with the same amount and currency should be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Equality_SameAmountAndCurrency_ShouldBeEqual(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount);
        var money2 = Money.Create(amount);
        
        return money1.Equals(money2) && 
               money1.GetHashCode() == money2.GetHashCode();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Two Money instances with different amounts should not be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Equality_DifferentAmounts_ShouldNotBeEqual(byte d1, byte d2, byte d3, byte d4)
    {
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        var amount2 = (d3 % 100) + (d4 % 10) / 10m + 0.02m; // Slightly different
        
        // Ensure amounts are actually different
        if (Math.Round(amount1, 2) == Math.Round(amount2, 2))
            return true; // Skip this test case
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        return !money1.Equals(money2);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 13: Money Value Object Validation
    /// **Validates: Requirements 3.7**
    /// 
    /// Two Money instances with same amount but different currencies should not be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Equality_DifferentCurrencies_ShouldNotBeEqual(byte d1, byte d2)
    {
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount, "BRL");
        var money2 = Money.Create(amount, "USD");
        
        return !money1.Equals(money2);
    }

    #endregion
}
