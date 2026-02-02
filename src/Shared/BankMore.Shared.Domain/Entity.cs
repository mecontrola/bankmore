using System;
using System.Collections.Generic;

namespace BankMore.Shared.Domain;

/// <summary>
/// Base class for all domain entities.
/// Entities have identity (Id) and support domain events.
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// Gets or sets the unique identifier for this entity.
    /// </summary>
    public int Id { get; protected set; }

    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>
    /// Gets the collection of domain events raised by this entity.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Adds a domain event to the entity's event collection.
    /// </summary>
    /// <param name="domainEvent">The domain event to add.</param>
    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Clears all domain events from the entity.
    /// Typically called after events have been dispatched.
    /// </summary>
    public void ClearDomainEvents()
        => _domainEvents.Clear();

    /// <summary>
    /// Determines whether the specified object is equal to the current entity.
    /// Two entities are equal if they have the same type and the same non-default Id.
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not Entity other) return false;
        if (GetType() != other.GetType()) return false;
        if (Id == default || other.Id == default) return false;
        return Id == other.Id;
    }

    /// <summary>
    /// Returns a hash code for this entity based on its type and Id.
    /// </summary>
    public override int GetHashCode()
        => Id == default
         ? base.GetHashCode()
         : HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity? left, Entity? right)
    {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;
        return left.Equals(right);
    }

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
