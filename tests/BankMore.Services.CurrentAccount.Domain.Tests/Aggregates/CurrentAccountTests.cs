using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Events;
using BankMore.Services.CurrentAccount.Domain.Exceptions;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Aggregates;

/// <summary>
/// Unit tests for the CurrentAccount aggregate root.
/// Tests creation, deactivation, transactions, balance calculation, and anonymization.
/// </summary>
public class CurrentAccountTests
{
    #region Helper Methods

    private static Document CreateValidDocument() => Document.Create("12345678909");

    private static CurrentAccountAggregate CreateValidAccount(
        string name = "John Doe",
        Document? document = null,
        string passwordHash = "hashed_password_123")
    {
        return CurrentAccountAggregate.Create(name, document ?? CreateValidDocument(), passwordHash);
    }

    #endregion

    #region Create Tests - Valid Inputs

    [Fact]
    public void Create_WithValidParameters_ShouldReturnAccount()
    {
        // Arrange
        var name = "John Doe";
        var document = CreateValidDocument();
        var passwordHash = "hashed_password_123";

        // Act
        var account = CurrentAccountAggregate.Create(name, document, passwordHash);

        // Assert
        account.Should().NotBeNull();
        account.Name.Should().Be(name);
        account.Document.Should().Be(document);
        account.PasswordHash.Should().Be(passwordHash);
    }

    [Fact]
    public void Create_ShouldGenerateUniqueAccountId()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.AccountId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void Create_ShouldGenerateValidAccountNumber()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.AccountNumber.Should().NotBeNull();
        account.AccountNumber.Value.Should().MatchRegex(@"^\d{4}-\d{5}$");
    }

    [Fact]
    public void Create_ShouldSetIsActiveToTrue()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldSetCreatedAtToCurrentUtcTime()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var account = CreateValidAccount();
        var afterCreation = DateTime.UtcNow;

        // Assert
        account.CreatedAt.Should().BeOnOrAfter(beforeCreation);
        account.CreatedAt.Should().BeOnOrBefore(afterCreation);
        account.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Create_ShouldHaveNullUpdatedAt()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void Create_ShouldHaveNullDeletedAt()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Create_ShouldHaveEmptyTransactions()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.Transactions.Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldRaiseAccountCreatedEvent()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.DomainEvents.Should().ContainSingle();
        var domainEvent = account.DomainEvents.First();
        domainEvent.Should().BeOfType<AccountCreatedEvent>();

        var accountCreatedEvent = (AccountCreatedEvent)domainEvent;
        accountCreatedEvent.AccountId.Should().Be(account.AccountId);
        accountCreatedEvent.AccountNumber.Should().Be(account.AccountNumber.Value);
    }

    #endregion

    #region Create Tests - Invalid Inputs

    [Fact]
    public void Create_WithNullName_ShouldThrowArgumentException()
    {
        // Arrange
        var document = CreateValidDocument();

        // Act
        var act = () => CurrentAccountAggregate.Create(null!, document, "password_hash");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Name cannot be null or empty.*")
            .WithParameterName("name");
    }

    [Fact]
    public void Create_WithEmptyName_ShouldThrowArgumentException()
    {
        // Arrange
        var document = CreateValidDocument();

        // Act
        var act = () => CurrentAccountAggregate.Create("", document, "password_hash");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Name cannot be null or empty.*")
            .WithParameterName("name");
    }

    [Fact]
    public void Create_WithWhitespaceName_ShouldThrowArgumentException()
    {
        // Arrange
        var document = CreateValidDocument();

        // Act
        var act = () => CurrentAccountAggregate.Create("   ", document, "password_hash");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Name cannot be null or empty.*")
            .WithParameterName("name");
    }

    [Fact]
    public void Create_WithNullDocument_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => CurrentAccountAggregate.Create("John Doe", null!, "password_hash");

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("document");
    }

    [Fact]
    public void Create_WithNullPasswordHash_ShouldThrowArgumentException()
    {
        // Arrange
        var document = CreateValidDocument();

        // Act
        var act = () => CurrentAccountAggregate.Create("John Doe", document, null!);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("PasswordHash cannot be null or empty.*")
            .WithParameterName("passwordHash");
    }

    [Fact]
    public void Create_WithEmptyPasswordHash_ShouldThrowArgumentException()
    {
        // Arrange
        var document = CreateValidDocument();

        // Act
        var act = () => CurrentAccountAggregate.Create("John Doe", document, "");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("PasswordHash cannot be null or empty.*")
            .WithParameterName("passwordHash");
    }

    #endregion

    #region Deactivate Tests

    [Fact]
    public void Deactivate_WhenActive_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        account.Deactivate();

        // Assert
        account.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_WhenActive_ShouldSetUpdatedAt()
    {
        // Arrange
        var account = CreateValidAccount();
        var beforeDeactivation = DateTime.UtcNow;

        // Act
        account.Deactivate();
        var afterDeactivation = DateTime.UtcNow;

        // Assert
        account.UpdatedAt.Should().NotBeNull();
        account.UpdatedAt!.Value.Should().BeOnOrAfter(beforeDeactivation);
        account.UpdatedAt!.Value.Should().BeOnOrBefore(afterDeactivation);
    }

    [Fact]
    public void Deactivate_WhenActive_ShouldRaiseAccountDeactivatedEvent()
    {
        // Arrange
        var account = CreateValidAccount();
        account.ClearDomainEvents(); // Clear the AccountCreatedEvent

        // Act
        account.Deactivate();

        // Assert
        account.DomainEvents.Should().ContainSingle();
        var domainEvent = account.DomainEvents.First();
        domainEvent.Should().BeOfType<AccountDeactivatedEvent>();

        var accountDeactivatedEvent = (AccountDeactivatedEvent)domainEvent;
        accountDeactivatedEvent.AccountId.Should().Be(account.AccountId);
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_ShouldThrowDomainException()
    {
        // Arrange
        var account = CreateValidAccount();
        account.Deactivate();

        // Act
        var act = () => account.Deactivate();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Account is already inactive")
            .Where(e => e.ErrorType == "ACCOUNT_INACTIVE");
    }

    #endregion

    #region AddTransaction Tests - Credit

    [Fact]
    public void AddTransaction_Credit_ShouldAddTransactionToCollection()
    {
        // Arrange
        var account = CreateValidAccount();
        var amount = Money.Create(100.00m);
        var requestId = Guid.NewGuid().ToString();

        // Act
        account.AddTransaction(TransactionType.Credit, amount, requestId);

        // Assert
        account.Transactions.Should().ContainSingle();
        var transaction = account.Transactions.First();
        transaction.Type.Should().Be(TransactionType.Credit);
        transaction.Amount.Should().Be(amount);
        transaction.RequestId.Should().Be(requestId);
    }

    [Fact]
    public void AddTransaction_Credit_ShouldSetUpdatedAt()
    {
        // Arrange
        var account = CreateValidAccount();
        var beforeTransaction = DateTime.UtcNow;

        // Act
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        var afterTransaction = DateTime.UtcNow;

        // Assert
        account.UpdatedAt.Should().NotBeNull();
        account.UpdatedAt!.Value.Should().BeOnOrAfter(beforeTransaction);
        account.UpdatedAt!.Value.Should().BeOnOrBefore(afterTransaction);
    }

    [Fact]
    public void AddTransaction_Credit_ShouldRaiseTransactionAddedEvent()
    {
        // Arrange
        var account = CreateValidAccount();
        account.ClearDomainEvents();
        var amount = Money.Create(100.00m);

        // Act
        account.AddTransaction(TransactionType.Credit, amount, Guid.NewGuid().ToString());

        // Assert
        account.DomainEvents.Should().ContainSingle();
        var domainEvent = account.DomainEvents.First();
        domainEvent.Should().BeOfType<TransactionAddedEvent>();

        var transactionAddedEvent = (TransactionAddedEvent)domainEvent;
        transactionAddedEvent.AccountId.Should().Be(account.AccountId);
        transactionAddedEvent.Type.Should().Be(TransactionType.Credit);
        transactionAddedEvent.Amount.Should().Be(amount);
    }

    [Fact]
    public void AddTransaction_CreditWithDescription_ShouldSetDescription()
    {
        // Arrange
        var account = CreateValidAccount();
        var description = "Salary deposit";

        // Act
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString(), description);

        // Assert
        account.Transactions.First().Description.Should().Be(description);
    }

    #endregion

    #region AddTransaction Tests - Debit

    [Fact]
    public void AddTransaction_Debit_WithSufficientFunds_ShouldAddTransaction()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());

        // Act
        account.AddTransaction(TransactionType.Debit, Money.Create(50.00m), Guid.NewGuid().ToString());

        // Assert
        account.Transactions.Should().HaveCount(2);
        account.Transactions.Last().Type.Should().Be(TransactionType.Debit);
    }

    [Fact]
    public void AddTransaction_Debit_WithExactBalance_ShouldAddTransaction()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());

        // Act
        account.AddTransaction(TransactionType.Debit, Money.Create(100.00m), Guid.NewGuid().ToString());

        // Assert
        account.Transactions.Should().HaveCount(2);
        account.CalculateBalance().Amount.Should().Be(0);
    }

    [Fact]
    public void AddTransaction_Debit_WithInsufficientFunds_ShouldThrowInsufficientFundsException()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(50.00m), Guid.NewGuid().ToString());
        var requestedAmount = Money.Create(100.00m);

        // Act
        var act = () => account.AddTransaction(TransactionType.Debit, requestedAmount, Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<InsufficientFundsException>()
            .Where(e => e.AvailableBalance.Amount == 50.00m)
            .Where(e => e.RequestedAmount.Amount == 100.00m)
            .Where(e => e.ErrorType == "INSUFFICIENT_FUNDS");
    }

    [Fact]
    public void AddTransaction_Debit_WithZeroBalance_ShouldThrowInsufficientFundsException()
    {
        // Arrange
        var account = CreateValidAccount();
        var requestedAmount = Money.Create(100.00m);

        // Act
        var act = () => account.AddTransaction(TransactionType.Debit, requestedAmount, Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<InsufficientFundsException>();
    }

    #endregion

    #region AddTransaction Tests - Inactive Account

    [Fact]
    public void AddTransaction_WhenInactive_ShouldThrowDomainException()
    {
        // Arrange
        var account = CreateValidAccount();
        account.Deactivate();

        // Act
        var act = () => account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cannot add transaction to inactive account")
            .Where(e => e.ErrorType == "ACCOUNT_INACTIVE");
    }

    [Fact]
    public void AddTransaction_DebitWhenInactive_ShouldThrowDomainException()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.Deactivate();

        // Act
        var act = () => account.AddTransaction(TransactionType.Debit, Money.Create(50.00m), Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cannot add transaction to inactive account")
            .Where(e => e.ErrorType == "ACCOUNT_INACTIVE");
    }

    #endregion

    #region AddTransaction Tests - Invalid Inputs

    [Fact]
    public void AddTransaction_WithNullAmount_ShouldThrowArgumentNullException()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var act = () => account.AddTransaction(TransactionType.Credit, null!, Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("amount");
    }

    [Fact]
    public void AddTransaction_WithNullRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var act = () => account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), null!);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("RequestId cannot be null or empty.*")
            .WithParameterName("requestId");
    }

    [Fact]
    public void AddTransaction_WithEmptyRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var act = () => account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), "");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("RequestId cannot be null or empty.*")
            .WithParameterName("requestId");
    }

    #endregion

    #region CalculateBalance Tests

    [Fact]
    public void CalculateBalance_WithNoTransactions_ShouldReturnZero()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var balance = account.CalculateBalance();

        // Assert
        balance.Amount.Should().Be(0);
    }

    [Fact]
    public void CalculateBalance_WithOnlyCredits_ShouldReturnSumOfCredits()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Credit, Money.Create(50.00m), Guid.NewGuid().ToString());

        // Act
        var balance = account.CalculateBalance();

        // Assert
        balance.Amount.Should().Be(150.00m);
    }

    [Fact]
    public void CalculateBalance_WithCreditsAndDebits_ShouldReturnDifference()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Debit, Money.Create(30.00m), Guid.NewGuid().ToString());

        // Act
        var balance = account.CalculateBalance();

        // Assert
        balance.Amount.Should().Be(70.00m);
    }

    [Theory]
    [InlineData(100, 50, 50)]
    [InlineData(1000, 500, 500)]
    [InlineData(100, 100, 0)]
    [InlineData(250.50, 100.25, 150.25)]
    public void CalculateBalance_WithVariousAmounts_ShouldReturnCorrectBalance(
        decimal credit, decimal debit, decimal expectedBalance)
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(credit), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Debit, Money.Create(debit), Guid.NewGuid().ToString());

        // Act
        var balance = account.CalculateBalance();

        // Assert
        balance.Amount.Should().Be(expectedBalance);
    }

    [Fact]
    public void CalculateBalance_WithMultipleTransactions_ShouldReturnCorrectBalance()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Credit, Money.Create(200.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Debit, Money.Create(50.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Credit, Money.Create(75.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Debit, Money.Create(125.00m), Guid.NewGuid().ToString());

        // Act
        var balance = account.CalculateBalance();

        // Assert
        // Credits: 100 + 200 + 75 = 375
        // Debits: 50 + 125 = 175
        // Balance: 375 - 175 = 200
        balance.Amount.Should().Be(200.00m);
    }

    #endregion

    #region Anonymize Tests

    [Fact]
    public void Anonymize_ShouldSetNameToAnonymized()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        account.Anonymize();

        // Assert
        account.Name.Should().Be("***ANONYMIZED***");
    }

    [Fact]
    public void Anonymize_ShouldPseudonymizeDocumentUsingSha256()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalDocumentValue = account.Document.Value;

        // Act
        account.Anonymize();

        // Assert
        // Document should be pseudonymized (not the original value)
        account.Document.Value.Should().NotBe(originalDocumentValue);
        // Document should be 11 digits (valid document format)
        account.Document.Value.Should().HaveLength(11);
        // Document should only contain digits
        account.Document.Value.Should().MatchRegex(@"^\d{11}$");
        // Document should NOT be all zeros (that's the old anonymization)
        account.Document.Value.Should().NotBe("00000000000");
    }

    [Fact]
    public void Anonymize_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        account.Anonymize();

        // Assert
        account.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Anonymize_ShouldSetDeletedAt()
    {
        // Arrange
        var account = CreateValidAccount();
        var beforeAnonymize = DateTime.UtcNow;

        // Act
        account.Anonymize();
        var afterAnonymize = DateTime.UtcNow;

        // Assert
        account.DeletedAt.Should().NotBeNull();
        account.DeletedAt!.Value.Should().BeOnOrAfter(beforeAnonymize);
        account.DeletedAt!.Value.Should().BeOnOrBefore(afterAnonymize);
    }

    [Fact]
    public void Anonymize_ShouldSetUpdatedAt()
    {
        // Arrange
        var account = CreateValidAccount();
        var beforeAnonymize = DateTime.UtcNow;

        // Act
        account.Anonymize();
        var afterAnonymize = DateTime.UtcNow;

        // Assert
        account.UpdatedAt.Should().NotBeNull();
        account.UpdatedAt!.Value.Should().BeOnOrAfter(beforeAnonymize);
        account.UpdatedAt!.Value.Should().BeOnOrBefore(afterAnonymize);
    }

    [Fact]
    public void Anonymize_ShouldPreserveTransactions()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.AddTransaction(TransactionType.Debit, Money.Create(50.00m), Guid.NewGuid().ToString());

        // Act
        account.Anonymize();

        // Assert
        account.Transactions.Should().HaveCount(2);
    }

    [Fact]
    public void Anonymize_ShouldPreserveAccountNumber()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalAccountNumber = account.AccountNumber.Value;

        // Act
        account.Anonymize();

        // Assert
        account.AccountNumber.Value.Should().Be(originalAccountNumber);
    }

    [Fact]
    public void Anonymize_ShouldPreserveAccountId()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalAccountId = account.AccountId;

        // Act
        account.Anonymize();

        // Assert
        account.AccountId.Should().Be(originalAccountId);
    }

    [Fact]
    public void Anonymize_SameDocument_ShouldProduceSamePseudonymizedValue()
    {
        // Arrange
        var document = CreateValidDocument();
        var account1 = CurrentAccountAggregate.Create("John Doe", document, "password_hash_1");
        var account2 = CurrentAccountAggregate.Create("Jane Doe", Document.Create("12345678909"), "password_hash_2");

        // Act
        account1.Anonymize();
        account2.Anonymize();

        // Assert - Same original document should produce same pseudonymized value (deterministic)
        account1.Document.Value.Should().Be(account2.Document.Value);
    }

    [Fact]
    public void Anonymize_DifferentDocuments_ShouldProduceDifferentPseudonymizedValues()
    {
        // Arrange
        var account1 = CurrentAccountAggregate.Create("John Doe", Document.Create("12345678909"), "password_hash_1");
        var account2 = CurrentAccountAggregate.Create("Jane Doe", Document.Create("98765432100"), "password_hash_2");

        // Act
        account1.Anonymize();
        account2.Anonymize();

        // Assert - Different original documents should produce different pseudonymized values
        account1.Document.Value.Should().NotBe(account2.Document.Value);
    }

    #endregion

    #region Entity Base Class Tests

    [Fact]
    public void CurrentAccount_ShouldInheritFromEntity()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.Should().BeAssignableTo<Entity>();
    }

    [Fact]
    public void CurrentAccount_ShouldImplementIAggregateRoot()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.Should().BeAssignableTo<IAggregateRoot>();
    }

    [Fact]
    public void CurrentAccount_ShouldHaveDefaultIdOfZero()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.Id.Should().Be(0);
    }

    [Fact]
    public void ClearDomainEvents_ShouldRemoveAllEvents()
    {
        // Arrange
        var account = CreateValidAccount();
        account.DomainEvents.Should().NotBeEmpty();

        // Act
        account.ClearDomainEvents();

        // Assert
        account.DomainEvents.Should().BeEmpty();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Create_WithLongName_ShouldAccept()
    {
        // Arrange
        var longName = new string('A', 200);
        var document = CreateValidDocument();

        // Act
        var account = CurrentAccountAggregate.Create(longName, document, "password_hash");

        // Assert
        account.Name.Should().Be(longName);
    }

    [Fact]
    public void Create_WithSpecialCharactersInName_ShouldAccept()
    {
        // Arrange
        var name = "João da Silva - Café ☕";
        var document = CreateValidDocument();

        // Act
        var account = CurrentAccountAggregate.Create(name, document, "password_hash");

        // Assert
        account.Name.Should().Be(name);
    }

    [Fact]
    public void Create_MultipleAccounts_ShouldHaveUniqueAccountIds()
    {
        // Act
        var account1 = CreateValidAccount();
        var account2 = CreateValidAccount();

        // Assert
        account1.AccountId.Should().NotBe(account2.AccountId);
    }

    [Fact]
    public void Create_MultipleAccounts_ShouldHaveDifferentAccountNumbers()
    {
        // Act
        var account1 = CreateValidAccount();
        var account2 = CreateValidAccount();

        // Assert
        // Note: There's a very small chance they could be the same due to random generation
        // but for practical purposes, they should be different
        account1.AccountNumber.Value.Should().NotBe(account2.AccountNumber.Value);
    }

    [Fact]
    public void AddTransaction_MultipleTransactions_ShouldMaintainOrder()
    {
        // Arrange
        var account = CreateValidAccount();
        var requestId1 = "REQ-001";
        var requestId2 = "REQ-002";
        var requestId3 = "REQ-003";

        // Act
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), requestId1);
        account.AddTransaction(TransactionType.Credit, Money.Create(50.00m), requestId2);
        account.AddTransaction(TransactionType.Debit, Money.Create(25.00m), requestId3);

        // Assert
        var transactions = account.Transactions.ToList();
        transactions[0].RequestId.Should().Be(requestId1);
        transactions[1].RequestId.Should().Be(requestId2);
        transactions[2].RequestId.Should().Be(requestId3);
    }

    #endregion

    #region Property 11: New Account Defaults

    [Fact]
    public void Property11_NewAccount_ShouldBeActive()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Property11_NewAccount_ShouldHaveZeroBalance()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.CalculateBalance().Amount.Should().Be(0);
    }

    [Fact]
    public void Property11_NewAccount_ShouldHaveValidAccountNumber()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.AccountNumber.Should().NotBeNull();
        account.AccountNumber.Value.Should().MatchRegex(@"^\d{4}-\d{5}$");
    }

    [Fact]
    public void Property11_NewAccount_ShouldHaveCreatedAtCloseToNow()
    {
        // Act
        var account = CreateValidAccount();

        // Assert
        account.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    #endregion

    #region Property 12: Inactive Account Operation Blocking

    [Fact]
    public void Property12_InactiveAccount_CreditShouldThrow()
    {
        // Arrange
        var account = CreateValidAccount();
        account.Deactivate();

        // Act
        var act = () => account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "ACCOUNT_INACTIVE");
    }

    [Fact]
    public void Property12_InactiveAccount_DebitShouldThrow()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), Guid.NewGuid().ToString());
        account.Deactivate();

        // Act
        var act = () => account.AddTransaction(TransactionType.Debit, Money.Create(50.00m), Guid.NewGuid().ToString());

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "ACCOUNT_INACTIVE");
    }

    #endregion

    #region Property 14: Balance Calculation Formula

    [Fact]
    public void Property14_Balance_ShouldEqualCreditsMinusDebits()
    {
        // Arrange
        var account = CreateValidAccount();
        var credits = new[] { 100.00m, 200.00m, 50.00m };
        var debits = new[] { 75.00m, 25.00m };

        foreach (var credit in credits)
            account.AddTransaction(TransactionType.Credit, Money.Create(credit), Guid.NewGuid().ToString());

        foreach (var debit in debits)
            account.AddTransaction(TransactionType.Debit, Money.Create(debit), Guid.NewGuid().ToString());

        // Act
        var balance = account.CalculateBalance();

        // Assert
        var expectedBalance = credits.Sum() - debits.Sum();
        balance.Amount.Should().Be(expectedBalance);
    }

    #endregion
}
