using System.Collections.Generic;
using System.Linq;

namespace BankMore.Shared.Domain;

/// <summary>
/// Base class for value objects.
/// Value objects are immutable and compared by their structural equality (their values),
/// not by identity.
/// </summary>
public abstract class ValueObject
{
    /// <summary>
    /// Gets the components that define equality for this value object.
    /// Derived classes must implement this to return all properties that should be compared.
    /// </summary>
    protected abstract IEnumerable<object?> GetEqualityComponents();

    /// <summary>
    /// Determines whether the specified object is equal to the current value object.
    /// Two value objects are equal if they have the same type and all equality components match.
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType()) return false;
        var other = (ValueObject)obj;
        return GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    /// <summary>
    /// Returns a hash code for this value object based on its equality components.
    /// </summary>
    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Select(x => x?.GetHashCode() ?? 0)
            .Aggregate((x, y) => x ^ y);
    }

    public static bool operator ==(ValueObject? left, ValueObject? right)
    {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;
        return left.Equals(right);
    }

    public static bool operator !=(ValueObject? left, ValueObject? right) => !(left == right);
}
