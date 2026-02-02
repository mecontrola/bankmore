using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Moq;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Repositories;

/// <summary>
/// Unit tests for CurrentAccountReadRepository.
/// Tests the read repository implementation using mocked IReadDbContext.
/// </summary>
public class CurrentAccountReadRepositoryTests
{
    private readonly Mock<IReadDbContext> _mockReadDbContext;
    private readonly CurrentAccountReadRepository _repository;

    public CurrentAccountReadRepositoryTests()
    {
        _mockReadDbContext = new Mock<IReadDbContext>();
        _repository = new CurrentAccountReadRepository(_mockReadDbContext.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullReadDbContext_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new CurrentAccountReadRepository(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("readDbContext");
    }

    #endregion

    #region GetBalanceAsync Tests

    [Fact]
    public async Task GetBalanceAsync_WhenAccountExists_ShouldReturnBalanceResult()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var expectedResult = new BalanceResult
        {
            AccountId = accountId,
            AccountNumber = "1234-56789",
            Name = "John Doe",
            Balance = 1000.00m,
            Currency = "BRL"
        };

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<BalanceResult>(
                It.IsAny<string>(),
                It.Is<object>(p => p.GetType().GetProperty("AccountId")!.GetValue(p)!.Equals(accountId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _repository.GetBalanceAsync(accountId);

        // Assert
        result.Should().NotBeNull();
        result!.AccountId.Should().Be(accountId);
        result.AccountNumber.Should().Be("1234-56789");
        result.Name.Should().Be("John Doe");
        result.Balance.Should().Be(1000.00m);
        result.Currency.Should().Be("BRL");
    }

    [Fact]
    public async Task GetBalanceAsync_WhenAccountDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<BalanceResult>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((BalanceResult?)null);

        // Act
        var result = await _repository.GetBalanceAsync(accountId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetBalanceAsync_ShouldUseOptimizedSqlWithAggregation()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        string? capturedSql = null;

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<BalanceResult>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?, CancellationToken>((sql, _, _) => capturedSql = sql)
            .ReturnsAsync((BalanceResult?)null);

        // Act
        await _repository.GetBalanceAsync(accountId);

        // Assert
        capturedSql.Should().NotBeNull();
        capturedSql.Should().Contain("SUM");
        capturedSql.Should().Contain("CASE WHEN");
        capturedSql.Should().Contain("Type = 'C'");
        capturedSql.Should().Contain("Type = 'D'");
    }

    #endregion

    #region GetTransactionsAsync Tests

    [Fact]
    public async Task GetTransactionsAsync_WhenTransactionsExist_ShouldReturnPagedResult()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactions = new List<TransactionDto>
        {
            new() { Id = 1, Type = "C", Amount = 100.00m, TransactionDate = DateTime.UtcNow, Description = "Deposit" },
            new() { Id = 2, Type = "D", Amount = 50.00m, TransactionDate = DateTime.UtcNow, Description = "Withdrawal" }
        };

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        _mockReadDbContext
            .Setup(x => x.QueryAsync<TransactionDto>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, 1, 10);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task GetTransactionsAsync_WhenNoTransactions_ShouldReturnEmptyPagedResult()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, 1, 10);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(-100, 1)]
    public async Task GetTransactionsAsync_WithInvalidPage_ShouldDefaultToPageOne(int invalidPage, int expectedPage)
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, invalidPage, 10);

        // Assert
        result.Page.Should().Be(expectedPage);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(-100, 10)]
    public async Task GetTransactionsAsync_WithInvalidPageSize_ShouldDefaultToTen(int invalidPageSize, int expectedPageSize)
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, 1, invalidPageSize);

        // Assert
        result.PageSize.Should().Be(expectedPageSize);
    }

    [Fact]
    public async Task GetTransactionsAsync_WithPageSizeOverMax_ShouldCapAtHundred()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, 1, 500);

        // Assert
        result.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task GetTransactionsAsync_ShouldCalculatePaginationCorrectly()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var transactions = new List<TransactionDto>
        {
            new() { Id = 1, Type = "C", Amount = 100.00m, TransactionDate = DateTime.UtcNow }
        };

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<int>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(25);

        _mockReadDbContext
            .Setup(x => x.QueryAsync<TransactionDto>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);

        // Act
        var result = await _repository.GetTransactionsAsync(accountId, 2, 10);

        // Assert
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeTrue();
    }

    #endregion

    #region GetAccountByCredentialsAsync Tests

    [Fact]
    public async Task GetAccountByCredentialsAsync_WhenAccountExists_ShouldReturnCredentials()
    {
        // Arrange
        var document = "12345678909";
        var expectedResult = new AccountCredentialsResult
        {
            AccountId = Guid.NewGuid(),
            PasswordHash = "hashed_password",
            IsActive = true
        };

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<AccountCredentialsResult>(
                It.IsAny<string>(),
                It.Is<object>(p => p.GetType().GetProperty("Document")!.GetValue(p)!.Equals(document)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _repository.GetAccountByCredentialsAsync(document);

        // Assert
        result.Should().NotBeNull();
        result!.AccountId.Should().Be(expectedResult.AccountId);
        result.PasswordHash.Should().Be("hashed_password");
        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetAccountByCredentialsAsync_WhenAccountDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var document = "12345678909";

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<AccountCredentialsResult>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountCredentialsResult?)null);

        // Act
        var result = await _repository.GetAccountByCredentialsAsync(document);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetAccountByCredentialsAsync_WithNullOrEmptyDocument_ShouldReturnNull(string? document)
    {
        // Act
        var result = await _repository.GetAccountByCredentialsAsync(document!);

        // Assert
        result.Should().BeNull();
        _mockReadDbContext.Verify(
            x => x.QueryFirstOrDefaultAsync<AccountCredentialsResult>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetAccountByCredentialsAsync_WithFormattedDocument_ShouldCleanToDigitsOnly()
    {
        // Arrange
        var formattedDocument = "123.456.789-09";
        var expectedCleanedDocument = "12345678909";
        string? capturedDocument = null;

        _mockReadDbContext
            .Setup(x => x.QueryFirstOrDefaultAsync<AccountCredentialsResult>(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?, CancellationToken>((_, param, _) =>
            {
                capturedDocument = param?.GetType().GetProperty("Document")?.GetValue(param)?.ToString();
            })
            .ReturnsAsync((AccountCredentialsResult?)null);

        // Act
        await _repository.GetAccountByCredentialsAsync(formattedDocument);

        // Assert
        capturedDocument.Should().Be(expectedCleanedDocument);
    }

    #endregion
}
