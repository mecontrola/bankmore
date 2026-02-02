namespace BankMore.Shared.Domain.Tests.TestEntities;

/// <summary>
/// Concrete implementation of Entity for testing purposes.
/// </summary>
public class TestEntity : Entity
{
    public string Name { get; private set; }

    public TestEntity(int id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>
    /// Sets the Id for testing purposes.
    /// </summary>
    public void SetId(int id)
    {
        Id = id;
    }

    /// <summary>
    /// Adds a domain event for testing purposes.
    /// </summary>
    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        AddDomainEvent(domainEvent);
    }
}

/// <summary>
/// A different entity type for testing type-based equality.
/// </summary>
public class AnotherTestEntity : Entity
{
    public string Description { get; private set; }

    public AnotherTestEntity(int id, string description)
    {
        Id = id;
        Description = description;
    }
}

/// <summary>
/// Test domain event for testing domain event functionality.
/// </summary>
public class TestDomainEvent(string eventData) : IDomainEvent
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
    public string EventData { get; } = eventData;
}