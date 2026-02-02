namespace BankMore.Shared.Domain.Tests.TestEntities;

/// <summary>
/// Concrete implementation of ValueObject for testing purposes.
/// A simple value object with a single string component.
/// </summary>
public class SingleComponentValueObject(string value) : ValueObject
{
    public string Value { get; } = value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}

/// <summary>
/// A value object with multiple components for testing complex equality.
/// </summary>
public class MultiComponentValueObject(string stringValue, int intValue, decimal decimalValue) : ValueObject
{
    public string StringValue { get; } = stringValue;
    public int IntValue { get; } = intValue;
    public decimal DecimalValue { get; } = decimalValue;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return StringValue;
        yield return IntValue;
        yield return DecimalValue;
    }
}

/// <summary>
/// A value object with nullable components for testing null handling.
/// </summary>
public class NullableComponentValueObject(string? nullableString, int? nullableInt) : ValueObject
{
    public string? NullableString { get; } = nullableString;
    public int? NullableInt { get; } = nullableInt;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return NullableString;
        yield return NullableInt;
    }
}

/// <summary>
/// A different value object type for testing type-based equality.
/// </summary>
public class AnotherSingleComponentValueObject(string value) : ValueObject
{
    public string Value { get; } = value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}