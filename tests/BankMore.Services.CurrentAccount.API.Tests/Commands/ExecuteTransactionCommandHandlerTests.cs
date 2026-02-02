using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Exceptions;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Moq;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.API.Tests.Commands;

/// <summary>
/// Unit tests for the ExecuteTransactionCommandHandler.
/// Tests transaction execution, validation, and balance calculations.
/// </summary>
/// <remarks>
/// Requirements: 4.1 - Add amount to balance for credits
/// Requirements: 4.2 - Verify sufficient balance for debits
/// Requirements: 4.3 - Reject with INSUFFICIENT_FUNDS if debit exceeds balance
/// Requirements: 4.5 - Persist transaction immediately
/// </remarks>
public class ExecuteTransactionCommandHandlerTests
{
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly ExecuteTransactionCommandHandler _handler;

    // Valid CPF for testing (passes Brazilian CPF validation algorithm)
    private const string ValidCpf = "12345678909";
    private const string ValidName = "John Doe";
    private const string HashedPassword = "hashed_password_value";

    private readonly Guid _accountId = Guid.NewGuid();

    public ExecuteTransactionCommandHandlerTests()
    {
        _accountRepositoryMock = new Mock<ICurrentAccountRepository>();
        _handler = new ExecuteTransactionCommandHandler(_accountRepositoryMock.Object);
    }

    private CurrentAccountAggregate CreateValidAccount()
    {
        var document = Document.Create(ValidCpf);
        return CurrentAccountAggregate.Create(ValidName, document, HashedPassword);
    }

    private CurrentAccountAggregate CreateAccountWithBalance(decimal balance)
    {
        var account = CreateValidAccount();
        if (balance > 0)
        {
            account.AddTransaction(TransactionType.Credit, Money.Create(balance), Guid.NewGuid().ToString());
        }
        return account;
    }

    #region Credit Transaction Tests

    [Fact]
    public async Task HandleAsync_WithValidCreditTransaction_ShouldReturnSuccessResult()
    {
        // Arrange
        var account = CreateValidAccount();
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: "Initial deposit",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.NewBalance.Should().Be(100.00m);
        result.TransactionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task HandleAsync_WithCreditTransaction_ShouldAddAmountToBalance()
    {
        // Arrange
        var account = CreateAccountWithBalance(500.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 200.00m,
            Description: "Additional deposit",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.NewBalance.Should().Be(700.00m);
    }

    [Fact]
    public async Task HandleAsync_WithCreditTransaction_ShouldPersistImmediately()
    {
        // Arrange
        var account = CreateValidAccount();
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        _accountRepositoryMock.Verify(
            r => r.UpdateAsync(account, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("Credit")]
    [InlineData("CREDIT")]
    [InlineData("credit")]
    [InlineData("C")]
    [InlineData("c")]
    public async Task HandleAsync_WithVariousCreditTypeFormats_ShouldAccept(string type)
    {
        // Arrange
        var account = CreateValidAccount();
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: type,
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.NewBalance.Should().Be(100.00m);
    }

    #endregion

    #region Debit Transaction Tests

    [Fact]
    public async Task HandleAsync_WithValidDebitTransaction_ShouldReturnSuccessResult()
    {
        // Arrange
        var account = CreateAccountWithBalance(500.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Debit",
            Amount: 200.00m,
            Description: "Withdrawal",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.NewBalance.Should().Be(300.00m);
    }

    [Fact]
    public async Task HandleAsync_WithDebitTransaction_ShouldSubtractAmountFromBalance()
    {
        // Arrange
        var account = CreateAccountWithBalance(1000.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Debit",
            Amount: 350.00m,
            Description: "Payment",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.NewBalance.Should().Be(650.00m);
    }

    [Fact]
    public async Task HandleAsync_WithDebitExceedingBalance_ShouldThrowInsufficientFundsException()
    {
        // Arrange
        var account = CreateAccountWithBalance(100.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Debit",
            Amount: 200.00m,
            Description: "Large withdrawal",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<InsufficientFundsException>();
    }

    [Fact]
    public async Task HandleAsync_WithDebitExceedingBalance_ShouldReturnInsufficientFundsErrorType()
    {
        // Arrange
        var account = CreateAccountWithBalance(50.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Debit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var exception = await Assert.ThrowsAsync<InsufficientFundsException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INSUFFICIENT_FUNDS");
        exception.AvailableBalance.Amount.Should().Be(50.00m);
        exception.RequestedAmount.Amount.Should().Be(100.00m);
    }

    [Fact]
    public async Task HandleAsync_WithDebitEqualToBalance_ShouldSucceed()
    {
        // Arrange
        var account = CreateAccountWithBalance(100.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Debit",
            Amount: 100.00m,
            Description: "Full withdrawal",
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.NewBalance.Should().Be(0.00m);
    }

    [Theory]
    [InlineData("Debit")]
    [InlineData("DEBIT")]
    [InlineData("debit")]
    [InlineData("D")]
    [InlineData("d")]
    public async Task HandleAsync_WithVariousDebitTypeFormats_ShouldAccept(string type)
    {
        // Arrange
        var account = CreateAccountWithBalance(500.00m);
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: type,
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.NewBalance.Should().Be(400.00m);
    }

    #endregion

    #region Account Validation Tests

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        var nonExistentAccountId = Guid.NewGuid();
        var command = new ExecuteTransactionCommand(
            AccountId: nonExistentAccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(nonExistentAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountAggregate?)null);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Account not found");
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldReturnInvalidAccountErrorType()
    {
        // Arrange
        var nonExistentAccountId = Guid.NewGuid();
        var command = new ExecuteTransactionCommand(
            AccountId: nonExistentAccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(nonExistentAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountAggregate?)null);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_ACCOUNT");
    }

    [Fact]
    public async Task HandleAsync_WithInactiveAccount_ShouldThrowDomainException()
    {
        // Arrange
        var account = CreateAccountWithBalance(500.00m);
        account.Deactivate(); // Deactivate the account

        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Cannot add transaction to inactive account");
    }

    #endregion

    #region Input Validation Tests

    [Fact]
    public async Task HandleAsync_WithNullCommand_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => _handler.HandleAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task HandleAsync_WithEmptyRequestId_ShouldThrowDomainException(string? requestId)
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: requestId!);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Request ID is required");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public async Task HandleAsync_WithInvalidAmount_ShouldThrowDomainException(decimal amount)
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: "Credit",
            Amount: amount,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Amount must be positive");
    }

    [Fact]
    public async Task HandleAsync_WithInvalidAmount_ShouldReturnInvalidValueErrorType()
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: "Credit",
            Amount: -50.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_VALUE");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task HandleAsync_WithEmptyTransactionType_ShouldThrowDomainException(string? type)
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: type!,
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Transaction type is required");
    }

    [Theory]
    [InlineData("Invalid")]
    [InlineData("Transfer")]
    [InlineData("X")]
    [InlineData("123")]
    public async Task HandleAsync_WithInvalidTransactionType_ShouldThrowDomainException(string type)
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: type,
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.Message.Contains("Invalid transaction type"));
    }

    [Fact]
    public async Task HandleAsync_WithInvalidTransactionType_ShouldReturnInvalidTypeErrorType()
    {
        // Arrange
        var command = new ExecuteTransactionCommand(
            AccountId: _accountId,
            Type: "InvalidType",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_TYPE");
    }

    #endregion

    #region Transaction Record Tests

    [Fact]
    public async Task HandleAsync_ShouldRecordTransactionWithCorrectDetails()
    {
        // Arrange
        var account = CreateValidAccount();
        var requestId = Guid.NewGuid().ToString();
        var description = "Test transaction";
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 150.75m,
            Description: description,
            RequestId: requestId);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        var transaction = account.Transactions.Last();
        transaction.Type.Should().Be(TransactionType.Credit);
        transaction.Amount.Amount.Should().Be(150.75m);
        transaction.RequestId.Should().Be(requestId);
        transaction.Description.Should().Be(description);
        transaction.TransactionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task HandleAsync_WithNullDescription_ShouldSucceed()
    {
        // Arrange
        var account = CreateValidAccount();
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 100.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        var transaction = account.Transactions.Last();
        transaction.Description.Should().BeNull();
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new ExecuteTransactionCommandHandler(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("accountRepository");
    }

    #endregion

    #region Balance Calculation Tests

    [Fact]
    public async Task HandleAsync_WithMultipleTransactions_ShouldCalculateCorrectBalance()
    {
        // Arrange
        var account = CreateValidAccount();
        
        // Add initial credit
        account.AddTransaction(TransactionType.Credit, Money.Create(1000.00m), Guid.NewGuid().ToString());
        // Add a debit
        account.AddTransaction(TransactionType.Debit, Money.Create(300.00m), Guid.NewGuid().ToString());
        // Current balance should be 700.00

        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 150.00m,
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.NewBalance.Should().Be(850.00m); // 1000 - 300 + 150 = 850
    }

    [Fact]
    public async Task HandleAsync_ShouldRoundAmountToTwoDecimalPlaces()
    {
        // Arrange
        var account = CreateValidAccount();
        var command = new ExecuteTransactionCommand(
            AccountId: account.AccountId,
            Type: "Credit",
            Amount: 100.999m, // Should be rounded to 101.00
            Description: null,
            RequestId: Guid.NewGuid().ToString());

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.NewBalance.Should().Be(101.00m);
    }

    #endregion
}
