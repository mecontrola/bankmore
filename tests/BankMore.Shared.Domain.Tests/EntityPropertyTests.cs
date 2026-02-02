using BankMore.Shared.Domain.Tests.TestEntities;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace BankMore.Shared.Domain.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
/// **Validates: Requirements 1.3, 1.6**
/// 
/// Property 1: Entity Equality and Domain Events
/// *For any* two Entity instances with the same type and non-default ID, they should be considered equal.
/// *For any* entity modification that adds a domain event, the event should be retrievable from the 
/// DomainEvents collection until cleared.
/// </summary>
public class EntityPropertyTests
{
    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two Entity instances with the same type and non-default ID, they should be considered equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_WithSameTypeAndNonDefaultId_ShouldBeEqual(PositiveInt positiveId, NonEmptyString name1, NonEmptyString name2)
    {
        var id = positiveId.Get;
        var entity1 = new TestEntity(id, name1.Get);
        var entity2 = new TestEntity(id, name2.Get);

        // Two entities with same type and same non-default ID should be equal
        var areEqual = entity1.Equals(entity2);
        var operatorEqual = entity1 == entity2;
        var hashCodesEqual = entity1.GetHashCode() == entity2.GetHashCode();

        return areEqual && operatorEqual && hashCodesEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two Entity instances with different IDs, they should not be considered equal.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_WithDifferentIds_ShouldNotBeEqual(PositiveInt id1, PositiveInt id2, NonEmptyString name)
    {
        // Skip if IDs are the same
        if (id1.Get == id2.Get)
            return true;

        var entity1 = new TestEntity(id1.Get, name.Get);
        var entity2 = new TestEntity(id2.Get, name.Get);

        // Two entities with different IDs should not be equal
        var areNotEqual = !entity1.Equals(entity2);
        var operatorNotEqual = entity1 != entity2;

        return areNotEqual && operatorNotEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any Entity with default ID (0), it should not be equal to any other entity.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_WithDefaultId_ShouldNotBeEqualToAnyEntity(NonNegativeInt otherId, NonEmptyString name1, NonEmptyString name2)
    {
        var entityWithDefaultId = new TestEntity(0, name1.Get);
        var otherEntity = new TestEntity(otherId.Get, name2.Get);

        // Entity with default ID should not be equal to any entity (including itself by value)
        var notEqualToOther = !entityWithDefaultId.Equals(otherEntity);

        return notEqualToOther;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any two Entity instances of different types, they should not be equal even with same ID.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_WithDifferentTypes_ShouldNotBeEqual(PositiveInt positiveId, NonEmptyString value)
    {
        var id = positiveId.Get;
        var testEntity = new TestEntity(id, value.Get);
        var anotherEntity = new AnotherTestEntity(id, value.Get);

        // Different entity types should not be equal even with same ID
        var areNotEqual = !testEntity.Equals(anotherEntity);

        return areNotEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any entity modification that adds a domain event, the event should be retrievable 
    /// from the DomainEvents collection until cleared.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_AddedDomainEvent_ShouldBeRetrievableUntilCleared(PositiveInt positiveId, NonEmptyString name, NonEmptyString eventData)
    {
        var id = positiveId.Get;
        var entity = new TestEntity(id, name.Get);
        var domainEvent = new TestDomainEvent(eventData.Get);

        // Initially, no domain events
        var initiallyEmpty = entity.DomainEvents.Count == 0;

        // Add domain event
        entity.RaiseDomainEvent(domainEvent);

        // Event should be retrievable
        var eventRetrievable = entity.DomainEvents.Count == 1 &&
                               entity.DomainEvents.Contains(domainEvent);

        // Clear events
        entity.ClearDomainEvents();

        // After clearing, no events
        var clearedEmpty = entity.DomainEvents.Count == 0;

        return initiallyEmpty && eventRetrievable && clearedEmpty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// For any sequence of domain events added to an entity, all events should be retrievable
    /// in the order they were added until cleared.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_MultipleDomainEvents_ShouldAllBeRetrievable(PositiveInt positiveId, NonEmptyString name, byte eventCountByte)
    {
        var id = positiveId.Get;
        // Limit event count to 1-10 for reasonable test performance
        var eventCount = Math.Max(1, Math.Min(10, eventCountByte % 10 + 1));

        var entity = new TestEntity(id, name.Get);
        var events = Enumerable.Range(1, eventCount)
            .Select(i => new TestDomainEvent($"Event_{i}"))
            .ToList();

        // Add all events
        foreach (var evt in events)
        {
            entity.RaiseDomainEvent(evt);
        }

        // All events should be retrievable
        var allEventsRetrievable = entity.DomainEvents.Count == eventCount &&
                                   events.All(e => entity.DomainEvents.Contains(e));

        // Clear and verify
        entity.ClearDomainEvents();
        var clearedEmpty = entity.DomainEvents.Count == 0;

        return allEventsRetrievable && clearedEmpty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// Entity equality should be reflexive (entity equals itself).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_Equality_ShouldBeReflexive(PositiveInt positiveId, NonEmptyString name)
    {
        var id = positiveId.Get;
        var entity = new TestEntity(id, name.Get);
        Entity sameEntity = entity;

        // Reference equality should work
        var referenceEqual = entity.Equals(entity);
        var operatorEqual = entity == sameEntity;

        return referenceEqual && operatorEqual;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 1: Entity Equality and Domain Events
    /// **Validates: Requirements 1.3, 1.6**
    /// 
    /// Entity equality should be symmetric.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Entity_Equality_ShouldBeSymmetric(PositiveInt positiveId, NonEmptyString name1, NonEmptyString name2)
    {
        var id = positiveId.Get;
        var entity1 = new TestEntity(id, name1.Get);
        var entity2 = new TestEntity(id, name2.Get);

        // If entity1 equals entity2, then entity2 should equal entity1
        var equals1To2 = entity1.Equals(entity2);
        var equals2To1 = entity2.Equals(entity1);

        return equals1To2 == equals2To1;
    }
}
