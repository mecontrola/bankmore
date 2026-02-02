using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Events;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Events;

/// <summary>
/// Unit tests for the TransactionAddedEvent domain event.
/// Validates: Requirements 1.6
/// </summary>
public class TransactionAddedEventTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.Should().NotBeNull();
        @event.AccountId.Should().Be(accountId);
        @event.TransactionId.Should().Be(transactionId);
        @event.Type.Should().Be(type);
        @event.Amount.Should().Be(amount);
    }

    [Fact]
    public void Constructor_ShouldSetOccurredOnToCurrentUtcTime()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);
        var beforeCreation = DateTime.UtcNow;

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);
        var afterCreation = DateTime.UtcNow;

        // Assert
        @event.OccurredOn.Should().BeOnOrAfter(beforeCreation);
        @event.OccurredOn.Should().BeOnOrBefore(afterCreation);
        @event.OccurredOn.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Constructor_WithCreditType_ShouldSetTypeToCredit()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, TransactionType.Credit, amount);

        // Assert
        @event.Type.Should().Be(TransactionType.Credit);
    }

    [Fact]
    public void Constructor_WithDebitType_ShouldSetTypeToDebit()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, TransactionType.Debit, amount);

        // Assert
        @event.Type.Should().Be(TransactionType.Debit);
    }

    [Fact]
    public void Constructor_WithEmptyAccountId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.Empty;
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.AccountId.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Constructor_WithZeroTransactionId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 0;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.TransactionId.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithNegativeTransactionId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = -1;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.TransactionId.Should().Be(-1);
    }

    [Fact]
    public void Constructor_WithNullAmount_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, null!);

        // Assert
        @event.Amount.Should().BeNull();
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void TransactionAddedEvent_ShouldImplementIDomainEvent()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.Should().BeAssignableTo<IDomainEvent>();
    }

    [Fact]
    public void OccurredOn_ShouldBeAccessibleThroughInterface()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Act
        IDomainEvent domainEvent = @event;

        // Assert
        domainEvent.OccurredOn.Should().Be(@event.OccurredOn);
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void TransactionAddedEvent_ShouldBeImmutable()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert - Properties should be read-only (verified by compilation)
        @event.AccountId.Should().Be(accountId);
        @event.TransactionId.Should().Be(transactionId);
        @event.Type.Should().Be(type);
        @event.Amount.Should().Be(amount);
    }

    [Fact]
    public void OccurredOn_ShouldNotChangeAfterCreation()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);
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
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var event1 = new TransactionAddedEvent(accountId, 1, TransactionType.Credit, amount);
        Thread.Sleep(10);
        var event2 = new TransactionAddedEvent(accountId, 2, TransactionType.Debit, amount);

        // Assert
        event2.OccurredOn.Should().BeOnOrAfter(event1.OccurredOn);
    }

    [Fact]
    public void MultipleEvents_ShouldHaveIndependentTransactionIds()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var event1 = new TransactionAddedEvent(accountId, 1, TransactionType.Credit, amount);
        var event2 = new TransactionAddedEvent(accountId, 2, TransactionType.Credit, amount);

        // Assert
        event1.TransactionId.Should().NotBe(event2.TransactionId);
    }

    #endregion

    #region Amount Tests

    [Theory]
    [InlineData(0.01)]
    [InlineData(1.00)]
    [InlineData(100.00)]
    [InlineData(1000.50)]
    [InlineData(999999.99)]
    public void Constructor_WithVariousAmounts_ShouldPreserveAmount(decimal amountValue)
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(amountValue);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.Amount.Amount.Should().Be(amountValue);
    }

    [Fact]
    public void Constructor_WithDifferentCurrency_ShouldPreserveCurrency()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m, "USD");

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.Amount.Currency.Should().Be("USD");
    }

    #endregion

    #region TransactionType Tests

    [Theory]
    [InlineData(TransactionType.Credit)]
    [InlineData(TransactionType.Debit)]
    public void Constructor_WithValidTransactionType_ShouldPreserveType(TransactionType type)
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = 123;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.Type.Should().Be(type);
    }

    #endregion

    #region Sealed Class Tests

    [Fact]
    public void TransactionAddedEvent_ShouldBeSealed()
    {
        // Assert
        typeof(TransactionAddedEvent).IsSealed.Should().BeTrue();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithMaxIntTransactionId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = int.MaxValue;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.TransactionId.Should().Be(int.MaxValue);
    }

    [Fact]
    public void Constructor_WithMinIntTransactionId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactionId = int.MinValue;
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);

        // Act
        var @event = new TransactionAddedEvent(accountId, transactionId, type, amount);

        // Assert
        @event.TransactionId.Should().Be(int.MinValue);
    }

    #endregion
}
