using BankMore.Shared.Domain.Tests.TestEntities;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Shared.Domain.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 2: ValueObject Equality
/// **Validates: Requirements 1.3, 1.6**
/// 
/// Property 2: ValueObject Equality
/// *For any* two ValueObject instances of the same type with identical equality components, 
/// they should be considered equal.
/// *For any* two ValueObject instances with different equality components, they should not be equal.
/// </summary>
public class ValueObjectPropertyTests
{
    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two ValueObject instances of the same type with identical equality components,
    /// they should be considered equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithIdenticalComponents_ShouldBeEqual(NonEmptyString value)
    {
        var vo1 = new SingleComponentValueObject(value.Get);
        var vo2 = new SingleComponentValueObject(value.Get);

        // Two value objects with same components should be equal
        var areEqual = vo1.Equals(vo2);
        var operatorEqual = vo1 == vo2;
        var hashCodesEqual = vo1.GetHashCode() == vo2.GetHashCode();

        return areEqual && operatorEqual && hashCodesEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two ValueObject instances with different equality components, they should not be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithDifferentComponents_ShouldNotBeEqual(NonEmptyString value1, NonEmptyString value2)
    {
        // Skip if values are the same
        if (value1.Get == value2.Get)
            return true;

        var vo1 = new SingleComponentValueObject(value1.Get);
        var vo2 = new SingleComponentValueObject(value2.Get);

        // Two value objects with different components should not be equal
        var areNotEqual = !vo1.Equals(vo2);
        var operatorNotEqual = vo1 != vo2;

        return areNotEqual && operatorNotEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two ValueObject instances with multiple identical components, they should be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithMultipleIdenticalComponents_ShouldBeEqual(NonEmptyString stringValue, int intValue, decimal decimalValue)
    {
        var vo1 = new MultiComponentValueObject(stringValue.Get, intValue, decimalValue);
        var vo2 = new MultiComponentValueObject(stringValue.Get, intValue, decimalValue);

        // Two value objects with same components should be equal
        var areEqual = vo1.Equals(vo2);
        var operatorEqual = vo1 == vo2;
        var hashCodesEqual = vo1.GetHashCode() == vo2.GetHashCode();

        return areEqual && operatorEqual && hashCodesEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two ValueObject instances where any component differs, they should not be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithAnyDifferentComponent_ShouldNotBeEqual(NonEmptyString stringValue, int intValue, decimal decimalValue, byte componentSelector)
    {
        var vo1 = new MultiComponentValueObject(stringValue.Get, intValue, decimalValue);

        // Create vo2 with one different component based on selector
        var componentToChange = componentSelector % 3;
        var vo2 = componentToChange switch
        {
            0 => new MultiComponentValueObject(stringValue.Get + "_different", intValue, decimalValue),
            1 => new MultiComponentValueObject(stringValue.Get, intValue + 1, decimalValue),
            _ => new MultiComponentValueObject(stringValue.Get, intValue, decimalValue + 0.01m)
        };

        // Two value objects with any different component should not be equal
        var areNotEqual = !vo1.Equals(vo2);
        var operatorNotEqual = vo1 != vo2;

        return areNotEqual && operatorNotEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two ValueObject instances of different types, they should not be equal
    /// even with identical component values.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithDifferentTypes_ShouldNotBeEqual(NonEmptyString value)
    {
        var vo1 = new SingleComponentValueObject(value.Get);
        var vo2 = new AnotherSingleComponentValueObject(value.Get);

        // Different types should not be equal even with same component values
        var areNotEqual = !vo1.Equals(vo2);

        return areNotEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// ValueObject equality should be reflexive (value object equals itself).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_Equality_ShouldBeReflexive(NonEmptyString value)
    {
        var vo = new SingleComponentValueObject(value.Get);
        ValueObject sameVo = vo;

        // Reference equality should work
        var referenceEqual = vo.Equals(vo);
        var operatorEqual = vo == sameVo;

        return referenceEqual && operatorEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// ValueObject equality should be symmetric.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_Equality_ShouldBeSymmetric(NonEmptyString value)
    {
        var vo1 = new SingleComponentValueObject(value.Get);
        var vo2 = new SingleComponentValueObject(value.Get);

        // If vo1 equals vo2, then vo2 should equal vo1
        var equals1To2 = vo1.Equals(vo2);
        var equals2To1 = vo2.Equals(vo1);

        return equals1To2 == equals2To1;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// ValueObject equality should be transitive.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_Equality_ShouldBeTransitive(NonEmptyString value)
    {
        var vo1 = new SingleComponentValueObject(value.Get);
        var vo2 = new SingleComponentValueObject(value.Get);
        var vo3 = new SingleComponentValueObject(value.Get);

        // If vo1 equals vo2 and vo2 equals vo3, then vo1 should equal vo3
        var equals1To2 = vo1.Equals(vo2);
        var equals2To3 = vo2.Equals(vo3);
        var equals1To3 = vo1.Equals(vo3);

        // Transitivity: if a=b and b=c then a=c
        return !equals1To2 || !equals2To3 || equals1To3;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// ValueObject with null components should handle equality correctly.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_WithNullComponents_ShouldHandleEqualityCorrectly(bool useNullString, bool useNullInt, int intValue)
    {
        string? stringValue = useNullString ? null : "test_value";
        int? nullableInt = useNullInt ? null : intValue;

        var vo1 = new NullableComponentValueObject(stringValue, nullableInt);
        var vo2 = new NullableComponentValueObject(stringValue, nullableInt);

        // Two value objects with same nullable components should be equal
        var areEqual = vo1.Equals(vo2);
        var operatorEqual = vo1 == vo2;
        var hashCodesEqual = vo1.GetHashCode() == vo2.GetHashCode();

        return areEqual && operatorEqual && hashCodesEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// ValueObject should not be equal to null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_ShouldNotBeEqualToNull(NonEmptyString value)
    {
        var vo = new SingleComponentValueObject(value.Get);

        // Value object should not be equal to null
        var notEqualToNull = !vo.Equals(null);
        var operatorNotEqualToNull = vo != null;

        return notEqualToNull && operatorNotEqualToNull;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// Two null ValueObjects should be equal when using operators.
    /// </summary>
    [Fact]
    public void ValueObject_BothNull_ShouldBeEqualWithOperators()
    {
        SingleComponentValueObject? vo1 = null;
        SingleComponentValueObject? vo2 = null;

        // Two null value objects should be equal
        (vo1 == vo2).Should().BeTrue();
        (vo1 != vo2).Should().BeFalse();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 2: ValueObject Equality
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// Null and non-null ValueObjects should not be equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValueObject_NullAndNonNull_ShouldNotBeEqual(NonEmptyString value)
    {
        SingleComponentValueObject? nullVo = null;
        var nonNullVo = new SingleComponentValueObject(value.Get);

        // Null and non-null should not be equal
        var notEqual1 = nullVo != nonNullVo;
        var notEqual2 = nonNullVo != nullVo;
        var notEqualOperator1 = !(nullVo == nonNullVo);
        var notEqualOperator2 = !(nonNullVo == nullVo);

        return notEqual1 && notEqual2 && notEqualOperator1 && notEqualOperator2;
    }
}
