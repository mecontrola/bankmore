using BankMore.Services.CurrentAccount.Domain.Events;
using BankMore.Shared.Domain;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Events;

/// <summary>
/// Unit tests for the AccountDeactivatedEvent domain event.
/// Validates: Requirements 1.6
/// </summary>
public class AccountDeactivatedEventTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidAccountId_ShouldCreateEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var @event = new AccountDeactivatedEvent(accountId);

        // Assert
        @event.Should().NotBeNull();
        @event.AccountId.Should().Be(accountId);
    }

    [Fact]
    public void Constructor_ShouldSetOccurredOnToCurrentUtcTime()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var beforeCreation = DateTime.UtcNow;

        // Act
        var @event = new AccountDeactivatedEvent(accountId);
        var afterCreation = DateTime.UtcNow;

        // Assert
        @event.OccurredOn.Should().BeOnOrAfter(beforeCreation);
        @event.OccurredOn.Should().BeOnOrBefore(afterCreation);
        @event.OccurredOn.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Constructor_WithEmptyAccountId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.Empty;

        // Act
        var @event = new AccountDeactivatedEvent(accountId);

        // Assert
        @event.AccountId.Should().Be(Guid.Empty);
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void AccountDeactivatedEvent_ShouldImplementIDomainEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var @event = new AccountDeactivatedEvent(accountId);

        // Assert
        @event.Should().BeAssignableTo<IDomainEvent>();
    }

    [Fact]
    public void OccurredOn_ShouldBeAccessibleThroughInterface()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var @event = new AccountDeactivatedEvent(accountId);

        // Act
        IDomainEvent domainEvent = @event;

        // Assert
        domainEvent.OccurredOn.Should().Be(@event.OccurredOn);
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void AccountDeactivatedEvent_ShouldBeImmutable()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var @event = new AccountDeactivatedEvent(accountId);

        // Assert - Properties should be read-only (verified by compilation)
        @event.AccountId.Should().Be(accountId);
    }

    [Fact]
    public void OccurredOn_ShouldNotChangeAfterCreation()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var @event = new AccountDeactivatedEvent(accountId);
        var originalOccurredOn = @event.OccurredOn;
        Thread.Sleep(10);

        // Assert
        @event.OccurredOn.Should().Be(originalOccurredOn);
    }

    #endregion

    #region Multiple Events Tests

    [Fact]
    public void MultipleEvents_ShouldHaveIndependentTimestamps()
    {
        // Arrange
        var accountId1 = Guid.NewGuid();
        var accountId2 = Guid.NewGuid();

        // Act
        var event1 = new AccountDeactivatedEvent(accountId1);
        Thread.Sleep(10);
        var event2 = new AccountDeactivatedEvent(accountId2);

        // Assert
        event2.OccurredOn.Should().BeOnOrAfter(event1.OccurredOn);
    }

    [Fact]
    public void MultipleEvents_ShouldHaveIndependentAccountIds()
    {
        // Arrange
        var accountId1 = Guid.NewGuid();
        var accountId2 = Guid.NewGuid();

        // Act
        var event1 = new AccountDeactivatedEvent(accountId1);
        var event2 = new AccountDeactivatedEvent(accountId2);

        // Assert
        event1.AccountId.Should().NotBe(event2.AccountId);
    }

    [Fact]
    public void SameAccountId_ShouldCreateDistinctEvents()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var event1 = new AccountDeactivatedEvent(accountId);
        Thread.Sleep(10);
        var event2 = new AccountDeactivatedEvent(accountId);

        // Assert
        event1.AccountId.Should().Be(event2.AccountId);
        event2.OccurredOn.Should().BeOnOrAfter(event1.OccurredOn);
    }

    #endregion

    #region Sealed Class Tests

    [Fact]
    public void AccountDeactivatedEvent_ShouldBeSealed()
    {
        // Assert
        typeof(AccountDeactivatedEvent).IsSealed.Should().BeTrue();
    }

    #endregion
}
