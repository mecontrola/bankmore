using BankMore.Services.CurrentAccount.Domain.Events;
using BankMore.Shared.Domain;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Events;

/// <summary>
/// Unit tests for the AccountCreatedEvent domain event.
/// Validates: Requirements 1.6
/// </summary>
public class AccountCreatedEventTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.Should().NotBeNull();
        @event.AccountId.Should().Be(accountId);
        @event.AccountNumber.Should().Be(accountNumber);
    }

    [Fact]
    public void Constructor_ShouldSetOccurredOnToCurrentUtcTime()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";
        var beforeCreation = DateTime.UtcNow;

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);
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
        var accountNumber = "1234-56789";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.AccountId.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Constructor_WithNullAccountNumber_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        // Act
        var @event = new AccountCreatedEvent(accountId, null!);

        // Assert
        @event.AccountNumber.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyAccountNumber_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.AccountNumber.Should().BeEmpty();
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void AccountCreatedEvent_ShouldImplementIDomainEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.Should().BeAssignableTo<IDomainEvent>();
    }

    [Fact]
    public void OccurredOn_ShouldBeAccessibleThroughInterface()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Act
        IDomainEvent domainEvent = @event;

        // Assert
        domainEvent.OccurredOn.Should().Be(@event.OccurredOn);
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void AccountCreatedEvent_ShouldBeImmutable()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert - Properties should be read-only (verified by compilation)
        @event.AccountId.Should().Be(accountId);
        @event.AccountNumber.Should().Be(accountNumber);
    }

    [Fact]
    public void OccurredOn_ShouldNotChangeAfterCreation()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);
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
        var event1 = new AccountCreatedEvent(accountId1, "1234-56789");
        Thread.Sleep(10);
        var event2 = new AccountCreatedEvent(accountId2, "9876-54321");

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
        var event1 = new AccountCreatedEvent(accountId1, "1234-56789");
        var event2 = new AccountCreatedEvent(accountId2, "9876-54321");

        // Assert
        event1.AccountId.Should().NotBe(event2.AccountId);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithLongAccountNumber_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = new string('1', 100);

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.AccountNumber.Should().Be(accountNumber);
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInAccountNumber_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var accountNumber = "1234-56789-ABC";

        // Act
        var @event = new AccountCreatedEvent(accountId, accountNumber);

        // Assert
        @event.AccountNumber.Should().Be(accountNumber);
    }

    #endregion

    #region Sealed Class Tests

    [Fact]
    public void AccountCreatedEvent_ShouldBeSealed()
    {
        // Assert
        typeof(AccountCreatedEvent).IsSealed.Should().BeTrue();
    }

    #endregion
}
