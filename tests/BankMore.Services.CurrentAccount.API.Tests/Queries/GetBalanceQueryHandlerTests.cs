using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace BankMore.Services.CurrentAccount.API.Tests.Queries;

/// <summary>
/// Unit tests for the GetBalanceQueryHandler.
/// Tests balance retrieval using Dapper-based read repository.
/// </summary>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// Requirements: 7.5 - Use a single optimized SQL query aggregating credits and debits
/// </remarks>
public class GetBalanceQueryHandlerTests
{
    private readonly Mock<ICurrentAccountReadRepository> _readRepositoryMock;
    private readonly GetBalanceQueryHandler _handler;

    private readonly Guid _accountId = Guid.NewGuid();
    private const string AccountNumber = "1234-56789";
    private const string HolderName = "John Doe";
    private const decimal Balance = 1500.50m;
    private const string Currency = "BRL";

    public GetBalanceQueryHandlerTests()
    {
        _readRepositoryMock = new Mock<ICurrentAccountReadRepository>();
        _handler = new GetBalanceQueryHandler(_readRepositoryMock.Object);
    }

    private BalanceResult CreateValidBalanceResult()
    {
        return new BalanceResult
        {
            AccountId = _accountId,
            AccountNumber = AccountNumber,
            Name = HolderName,
            Balance = Balance,
            Currency = Currency
        };
    }

    [Fact]
    public async Task HandleAsync_WithValidAccountId_ShouldReturnBalanceResult()
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = CreateValidBalanceResult();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Should().NotBeNull();
        result.AccountId.Should().Be(_accountId);
        result.AccountNumber.Should().Be(AccountNumber);
        result.Name.Should().Be(HolderName);
        result.Balance.Should().Be(Balance);
        result.Currency.Should().Be(Currency);
    }

    [Fact]
    public async Task HandleAsync_WithValidAccountId_ShouldCallReadRepository()
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = CreateValidBalanceResult();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        await _handler.HandleAsync(query);

        // Assert
        _readRepositoryMock.Verify(
            r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        var nonExistentAccountId = Guid.NewGuid();
        var query = new GetBalanceQuery(nonExistentAccountId);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(nonExistentAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BalanceResult?)null);

        // Act
        var act = () => _handler.HandleAsync(query);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Account not found");
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldReturnAccountNotFoundErrorType()
    {
        // Arrange
        var nonExistentAccountId = Guid.NewGuid();
        var query = new GetBalanceQuery(nonExistentAccountId);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(nonExistentAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BalanceResult?)null);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(query));

        // Assert
        exception.ErrorType.Should().Be("ACCOUNT_NOT_FOUND");
    }

    [Fact]
    public async Task HandleAsync_WithEmptyGuid_ShouldThrowDomainException()
    {
        // Arrange
        var query = new GetBalanceQuery(Guid.Empty);

        // Act
        var act = () => _handler.HandleAsync(query);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Account not found");
    }

    [Fact]
    public async Task HandleAsync_WithEmptyGuid_ShouldReturnAccountNotFoundErrorType()
    {
        // Arrange
        var query = new GetBalanceQuery(Guid.Empty);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(query));

        // Assert
        exception.ErrorType.Should().Be("ACCOUNT_NOT_FOUND");
    }

    [Fact]
    public async Task HandleAsync_WithNullQuery_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => _handler.HandleAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullReadRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new GetBalanceQueryHandler(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("readRepository");
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnCorrectCurrency()
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = CreateValidBalanceResult();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Currency.Should().Be("BRL", "Default currency should be BRL (Brazilian Real)");
    }

    [Fact]
    public async Task HandleAsync_WithZeroBalance_ShouldReturnZeroBalance()
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = new BalanceResult
        {
            AccountId = _accountId,
            AccountNumber = AccountNumber,
            Name = HolderName,
            Balance = 0m,
            Currency = Currency
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Balance.Should().Be(0m);
    }

    [Fact]
    public async Task HandleAsync_WithNegativeBalance_ShouldReturnNegativeBalance()
    {
        // Arrange - Edge case: negative balance (overdraft scenario)
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = new BalanceResult
        {
            AccountId = _accountId,
            AccountNumber = AccountNumber,
            Name = HolderName,
            Balance = -100.50m,
            Currency = Currency
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Balance.Should().Be(-100.50m);
    }

    [Fact]
    public async Task HandleAsync_WithLargeBalance_ShouldReturnCorrectBalance()
    {
        // Arrange - Test with large balance value
        var query = new GetBalanceQuery(_accountId);
        var largeBalance = 999999999.99m;
        var balanceResult = new BalanceResult
        {
            AccountId = _accountId,
            AccountNumber = AccountNumber,
            Name = HolderName,
            Balance = largeBalance,
            Currency = Currency
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Balance.Should().Be(largeBalance);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationToken()
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = CreateValidBalanceResult();
        var cancellationToken = new CancellationToken();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, cancellationToken))
            .ReturnsAsync(balanceResult);

        // Act
        await _handler.HandleAsync(query, cancellationToken);

        // Assert
        _readRepositoryMock.Verify(
            r => r.GetBalanceAsync(_accountId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnLastUpdatedAsNull()
    {
        // Arrange - LastUpdated is not currently returned by the read repository
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = CreateValidBalanceResult();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.LastUpdated.Should().BeNull();
    }

    [Theory]
    [InlineData("0001-00001")]
    [InlineData("9999-99999")]
    [InlineData("5555-12345")]
    public async Task HandleAsync_WithDifferentAccountNumbers_ShouldReturnCorrectAccountNumber(string accountNumber)
    {
        // Arrange
        var query = new GetBalanceQuery(_accountId);
        var balanceResult = new BalanceResult
        {
            AccountId = _accountId,
            AccountNumber = accountNumber,
            Name = HolderName,
            Balance = Balance,
            Currency = Currency
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.AccountNumber.Should().Be(accountNumber);
    }
}
