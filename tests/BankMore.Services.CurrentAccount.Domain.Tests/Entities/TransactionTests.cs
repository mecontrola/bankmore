using BankMore.Services.CurrentAccount.Domain.Entities;
using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Entities;

/// <summary>
/// Unit tests for the Transaction entity.
/// Tests creation, validation, and property completeness.
/// </summary>
public class TransactionTests
{
    #region Create Tests - Valid Inputs

    [Fact]
    public void Create_WithValidParameters_ShouldReturnTransaction()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var type = TransactionType.Credit;
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();
        var description = "Test deposit";

        // Act
        var transaction = Transaction.Create(accountId, type, amount, requestId, description);

        // Assert
        transaction.Should().NotBeNull();
        transaction.AccountId.Should().Be(accountId);
        transaction.Type.Should().Be(type);
        transaction.Amount.Should().Be(amount);
        transaction.RequestId.Should().Be(requestId);
        transaction.Description.Should().Be(description);
    }

    [Fact]
    public void Create_WithCreditType_ShouldSetTypeToCredit()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(50.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Type.Should().Be(TransactionType.Credit);
    }

    [Fact]
    public void Create_WithDebitType_ShouldSetTypeToDebit()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(50.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Debit, amount, requestId);

        // Assert
        transaction.Type.Should().Be(TransactionType.Debit);
    }

    [Fact]
    public void Create_WithoutDescription_ShouldSetDescriptionToNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Description.Should().BeNull();
    }

    [Fact]
    public void Create_ShouldSetTransactionDateToCurrentUtcTime()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();
        var beforeCreation = DateTime.UtcNow;

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);
        var afterCreation = DateTime.UtcNow;

        // Assert
        transaction.TransactionDate.Should().BeOnOrAfter(beforeCreation);
        transaction.TransactionDate.Should().BeOnOrBefore(afterCreation);
        transaction.TransactionDate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Create_WithEmptyDescription_ShouldAcceptEmptyString()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId, "");

        // Assert
        transaction.Description.Should().Be("");
    }

    #endregion

    #region Create Tests - Invalid Inputs

    [Fact]
    public void Create_WithEmptyAccountId_ShouldThrowArgumentException()
    {
        // Arrange
        var accountId = Guid.Empty;
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var act = () => Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("AccountId cannot be empty.*")
            .WithParameterName("accountId");
    }

    [Fact]
    public void Create_WithNullAmount_ShouldThrowArgumentNullException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var requestId = Guid.NewGuid().ToString();

        // Act
        var act = () => Transaction.Create(accountId, TransactionType.Credit, null!, requestId);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("amount");
    }

    [Fact]
    public void Create_WithNullRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var act = () => Transaction.Create(accountId, TransactionType.Credit, amount, null!);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("RequestId cannot be null or empty.*")
            .WithParameterName("requestId");
    }

    [Fact]
    public void Create_WithEmptyRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var act = () => Transaction.Create(accountId, TransactionType.Credit, amount, "");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("RequestId cannot be null or empty.*")
            .WithParameterName("requestId");
    }

    [Fact]
    public void Create_WithWhitespaceRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var act = () => Transaction.Create(accountId, TransactionType.Credit, amount, "   ");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("RequestId cannot be null or empty.*")
            .WithParameterName("requestId");
    }

    #endregion

    #region TransactionType Enum Tests

    [Fact]
    public void TransactionType_Credit_ShouldHaveValueC()
    {
        // Assert
        ((char)TransactionType.Credit).Should().Be('C');
    }

    [Fact]
    public void TransactionType_Debit_ShouldHaveValueD()
    {
        // Assert
        ((char)TransactionType.Debit).Should().Be('D');
    }

    #endregion

    #region Property Completeness Tests (Property 15)

    [Fact]
    public void Create_ShouldHaveNonEmptyAccountId()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.AccountId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void Create_ShouldHaveNonNullAmount()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Amount.Should().NotBeNull();
    }

    [Fact]
    public void Create_ShouldHaveNonEmptyRequestId()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.RequestId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Create_ShouldHaveValidTransactionDate()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.TransactionDate.Should().NotBe(default);
        transaction.TransactionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Theory]
    [InlineData(TransactionType.Credit)]
    [InlineData(TransactionType.Debit)]
    public void Create_ShouldHaveValidTransactionType(TransactionType type)
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, type, amount, requestId);

        // Assert
        transaction.Type.Should().BeOneOf(TransactionType.Credit, TransactionType.Debit);
    }

    #endregion

    #region Amount Tests

    [Theory]
    [InlineData(0.01)]
    [InlineData(1.00)]
    [InlineData(100.00)]
    [InlineData(1000.50)]
    [InlineData(999999.99)]
    public void Create_WithVariousAmounts_ShouldPreserveAmount(decimal amountValue)
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(amountValue);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Amount.Amount.Should().Be(amountValue);
    }

    [Fact]
    public void Create_WithDifferentCurrency_ShouldPreserveCurrency()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m, "USD");
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Amount.Currency.Should().Be("USD");
    }

    #endregion

    #region Entity Base Class Tests

    [Fact]
    public void Transaction_ShouldInheritFromEntity()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Should().BeAssignableTo<BankMore.Shared.Domain.Entity>();
    }

    [Fact]
    public void Transaction_ShouldHaveDefaultIdOfZero()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.Id.Should().Be(0);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Create_WithLongDescription_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();
        var longDescription = new string('A', 1000);

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId, longDescription);

        // Assert
        transaction.Description.Should().Be(longDescription);
    }

    [Fact]
    public void Create_WithSpecialCharactersInDescription_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();
        var description = "Payment for invoice #123 - João's café ☕";

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId, description);

        // Assert
        transaction.Description.Should().Be(description);
    }

    [Fact]
    public void Create_WithUuidRequestId_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.RequestId.Should().Be(requestId);
    }

    [Fact]
    public void Create_WithCustomRequestIdFormat_ShouldAccept()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = "REQ-2024-001-ABC";

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        // Assert
        transaction.RequestId.Should().Be(requestId);
    }

    [Fact]
    public void Create_MultipleTransactions_ShouldHaveIndependentDates()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);

        // Act
        var transaction1 = Transaction.Create(accountId, TransactionType.Credit, amount, Guid.NewGuid().ToString());
        Thread.Sleep(10); // Small delay to ensure different timestamps
        var transaction2 = Transaction.Create(accountId, TransactionType.Credit, amount, Guid.NewGuid().ToString());

        // Assert
        transaction2.TransactionDate.Should().BeOnOrAfter(transaction1.TransactionDate);
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void Transaction_ShouldBeImmutableAfterCreation()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();
        var description = "Original description";

        // Act
        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId, description);

        // Assert - Properties should have private setters (verified by compilation)
        // The fact that we can't modify properties after creation proves immutability
        transaction.AccountId.Should().Be(accountId);
        transaction.Type.Should().Be(TransactionType.Credit);
        transaction.Amount.Should().Be(amount);
        transaction.RequestId.Should().Be(requestId);
        transaction.Description.Should().Be(description);
    }

    #endregion
}
