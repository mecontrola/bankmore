using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck.Xunit;

namespace BankMore.Services.Transfer.Domain.Tests.ValueObjects;

/// <summary>
/// Feature: transfer-api, Property Tests for Money Value Object
/// 
/// Property 7: Non-Positive Amount Rejection
/// *For any* transfer request with amount &lt;= 0 (zero or negative), the Transfer_Service 
/// SHALL reject the request with error type INVALID_VALUE without creating a transfer record.
/// 
/// Property 8: Monetary Amount Rounding
/// *For any* monetary amount in the system (transfer amount, fee, totalAmount), the value 
/// SHALL be rounded to exactly 2 decimal places.
/// 
/// **Validates: Requirements 3.1, 3.3**
/// </summary>
public class MoneyPropertyTests
{
    #region Property 7: Non-Positive Amount Rejection

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// For any negative decimal value, Money.Create() should throw a DomainException
    /// with error type INVALID_VALUE.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNegativeAmount_ShouldThrowDomainExceptionWithInvalidValue(byte d1, byte d2, byte d3)
    {
        // Generate a negative amount from bytes (ensure it's always negative)
        var amount = -((d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + 0.01m);
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_VALUE";
        }
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// For any integer converted to a negative decimal, Money.Create() should throw 
    /// a DomainException with error type INVALID_VALUE.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNegativeIntegerAmount_ShouldThrowDomainExceptionWithInvalidValue(int rawValue)
    {
        // Generate a negative decimal from the raw value
        var amount = -Math.Abs(rawValue / 100m) - 0.01m;
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_VALUE";
        }
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// Money.Create(0) should throw a DomainException with error type INVALID_VALUE.
    /// Zero is not a valid transfer amount.
    /// </summary>
    [Fact]
    public void Create_WithZeroAmount_ShouldThrowDomainExceptionWithInvalidValue()
    {
        // Act
        var act = () => Money.Create(0);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_VALUE");
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// For any very small negative amount (close to zero but negative), 
    /// Money.Create() should throw a DomainException with error type INVALID_VALUE.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithSmallNegativeAmount_ShouldThrowDomainExceptionWithInvalidValue(byte d1)
    {
        // Generate a small negative amount (between -0.01 and -0.99)
        var amount = -((d1 % 99) + 1) / 100m;
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_VALUE";
        }
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// For any large negative amount, Money.Create() should throw a DomainException
    /// with error type INVALID_VALUE.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithLargeNegativeAmount_ShouldThrowDomainExceptionWithInvalidValue(int rawValue)
    {
        // Generate a large negative amount
        var amount = -(Math.Abs(rawValue % 1000000) + 1000m);
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_VALUE";
        }
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// For any positive amount, Money.Create() should succeed and NOT throw an exception.
    /// This is the inverse property - positive amounts should be accepted.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithPositiveAmount_ShouldSucceed(byte d1, byte d2)
    {
        // Generate a positive amount (ensure it's always positive)
        var amount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        
        try
        {
            var money = Money.Create(amount);
            return money.Amount > 0;
        }
        catch (DomainException)
        {
            return false; // Should not throw for positive amounts
        }
    }

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// The error message for non-positive amounts should indicate the amount must be positive.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNonPositiveAmount_ErrorMessageShouldIndicatePositiveRequired(byte d1)
    {
        // Generate a non-positive amount
        var amount = -(d1 % 100 + 0.01m);
        
        try
        {
            Money.Create(amount);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.Message.Contains("positive", StringComparison.OrdinalIgnoreCase);
        }
    }

    #endregion

    #region Property 8: Monetary Amount Rounding

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For any monetary amount, Money.Create() should round the value to exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldRoundToExactlyTwoDecimalPlaces(byte d1, byte d2, byte d3, byte d4)
    {
        // Generate an amount with more than 2 decimal places
        var rawAmount = (d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + (d4 % 10) / 10000m + 0.01m;
        var expectedRounded = Math.Round(rawAmount, 2);
        
        var money = Money.Create(rawAmount);
        
        return money.Amount == expectedRounded;
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For any monetary amount, the resulting Money.Amount should have at most 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ResultShouldHaveAtMostTwoDecimalPlaces(int rawValue)
    {
        // Generate a positive amount with potentially many decimal places
        var amount = Math.Abs(rawValue % 1000000) / 1000m + 0.001m;
        
        var money = Money.Create(amount);
        
        // Verify the amount has at most 2 decimal places by checking if 
        // multiplying by 100 gives a whole number
        var multiplied = money.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For any two Money values, the Add operation should round the result to exactly 2 decimal places.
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
        var multiplied = result.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For any two Money values where subtraction is valid, the Subtract operation 
    /// should round the result to exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Subtract_ShouldRoundResultToTwoDecimalPlaces(byte d1, byte d2, byte d3, byte d4)
    {
        // Ensure first amount is larger to avoid negative result
        var amount1 = (d1 % 100) + (d2 % 10) / 10m + 50.01m;
        var amount2 = (d3 % 50) + (d4 % 10) / 10m + 0.01m;
        
        var money1 = Money.Create(amount1);
        var money2 = Money.Create(amount2);
        
        var result = money1.Subtract(money2);
        
        // Verify the result has at most 2 decimal places
        var multiplied = result.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For amounts with exactly 3 decimal places, rounding should follow standard 
    /// banker's rounding (round half to even) or standard rounding.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithThreeDecimalPlaces_ShouldRoundCorrectly(byte d1, byte d2, byte d3)
    {
        // Generate an amount with exactly 3 decimal places
        var amount = (d1 % 100) + (d2 % 10) / 10m + (d3 % 10) / 100m + 0.005m;
        var expectedRounded = Math.Round(amount, 2);
        
        var money = Money.Create(amount);
        
        return money.Amount == expectedRounded;
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For amounts with many decimal places (high precision), rounding should 
    /// still produce exactly 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithHighPrecisionAmount_ShouldRoundToTwoDecimalPlaces(int rawValue)
    {
        // Generate a high precision amount
        var amount = Math.Abs(rawValue % 1000000) / 100000m + 0.00001m;
        
        var money = Money.Create(amount);
        
        // Verify the amount has at most 2 decimal places
        var multiplied = money.Amount * 100;
        return multiplied == Math.Floor(multiplied);
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For amounts that are already rounded to 2 decimal places, 
    /// the value should remain unchanged.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithAlreadyRoundedAmount_ShouldRemainUnchanged(byte d1, byte d2)
    {
        // Generate an amount with exactly 2 decimal places
        var amount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        var roundedAmount = Math.Round(amount, 2);
        
        var money = Money.Create(roundedAmount);
        
        return money.Amount == roundedAmount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For whole number amounts (no decimal places), the value should remain unchanged.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithWholeNumberAmount_ShouldRemainUnchanged(byte d1)
    {
        // Generate a whole number amount
        var amount = (decimal)(d1 % 100 + 1);
        
        var money = Money.Create(amount);
        
        return money.Amount == amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// For amounts with one decimal place, the value should remain unchanged 
    /// (as it's already within 2 decimal places).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithOneDecimalPlace_ShouldRemainUnchanged(byte d1, byte d2)
    {
        // Generate an amount with exactly 1 decimal place
        var amount = (d1 % 100) + (d2 % 10) / 10m + 0.1m;
        
        var money = Money.Create(amount);
        
        return money.Amount == amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// The rounding should be consistent - creating Money with the same amount 
    /// multiple times should always produce the same rounded result.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldBeConsistentAcrossMultipleCalls(byte d1, byte d2, byte d3)
    {
        // Generate an amount with more than 2 decimal places
        var amount = (d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + 0.01m;
        
        var money1 = Money.Create(amount);
        var money2 = Money.Create(amount);
        var money3 = Money.Create(amount);
        
        return money1.Amount == money2.Amount && money2.Amount == money3.Amount;
    }

    #endregion

    #region Combined Properties - Rounding and Validation

    /// <summary>
    /// Feature: transfer-api, Property 7 &amp; 8: Combined Validation and Rounding
    /// **Validates: Requirements 3.1, 3.3**
    /// 
    /// For any positive amount, the Money value should be both valid (positive) 
    /// and properly rounded to 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithPositiveAmount_ShouldBeValidAndRounded(byte d1, byte d2, byte d3)
    {
        // Generate a positive amount with more than 2 decimal places
        var rawAmount = (d1 % 100) + (d2 % 100) / 100m + (d3 % 10) / 1000m + 0.01m;
        var expectedRounded = Math.Round(rawAmount, 2);
        
        var money = Money.Create(rawAmount);
        
        // Verify both properties: positive and rounded
        var isPositive = money.Amount > 0;
        var isRounded = money.Amount == expectedRounded;
        var hasAtMostTwoDecimals = (money.Amount * 100) == Math.Floor(money.Amount * 100);
        
        return isPositive && isRounded && hasAtMostTwoDecimals;
    }

    /// <summary>
    /// Feature: transfer-api, Property 7 &amp; 8: Combined Validation and Rounding
    /// **Validates: Requirements 3.1, 3.3**
    /// 
    /// For any amount that is zero or negative (before rounding), Money.Create() should throw 
    /// a DomainException with error type INVALID_VALUE.
    /// Note: The validation happens before rounding, so very small positive amounts 
    /// (like 0.001) will pass validation even if they round to 0.00.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithZeroOrNegativeAmount_ShouldThrow(byte d1)
    {
        // Generate a zero or negative amount
        var amount = -(d1 % 100) / 100m; // 0.00 to -0.99
        
        if (amount <= 0)
        {
            try
            {
                Money.Create(amount);
                return false; // Should have thrown
            }
            catch (DomainException ex)
            {
                return ex.ErrorType == "INVALID_VALUE";
            }
        }
        
        // If the amount is positive, it should succeed
        return true;
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Feature: transfer-api, Property 7: Non-Positive Amount Rejection
    /// **Validates: Requirements 3.1**
    /// 
    /// The smallest possible negative amount should still be rejected.
    /// </summary>
    [Fact]
    public void Create_WithSmallestNegativeAmount_ShouldThrowDomainException()
    {
        // Act
        var act = () => Money.Create(-0.01m);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_VALUE");
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// The smallest valid positive amount (0.01) should be accepted and remain unchanged.
    /// </summary>
    [Fact]
    public void Create_WithSmallestPositiveAmount_ShouldSucceed()
    {
        // Act
        var money = Money.Create(0.01m);

        // Assert
        money.Amount.Should().Be(0.01m);
    }

    /// <summary>
    /// Feature: transfer-api, Property 8: Monetary Amount Rounding
    /// **Validates: Requirements 3.3**
    /// 
    /// Large amounts should still be properly rounded to 2 decimal places.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithLargeAmount_ShouldRoundToTwoDecimalPlaces(int rawValue)
    {
        // Generate a large positive amount with many decimal places
        var amount = Math.Abs(rawValue % 1000000) + 0.12345m;
        var expectedRounded = Math.Round(amount, 2);
        
        var money = Money.Create(amount);
        
        return money.Amount == expectedRounded;
    }

    #endregion
}
