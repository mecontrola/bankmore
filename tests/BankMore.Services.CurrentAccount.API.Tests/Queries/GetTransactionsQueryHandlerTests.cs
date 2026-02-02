using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace BankMore.Services.CurrentAccount.API.Tests.Queries;

/// <summary>
/// Unit tests for the GetTransactionsQueryHandler.
/// Tests paginated transaction retrieval using Dapper-based read repository.
/// </summary>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// </remarks>
public class GetTransactionsQueryHandlerTests
{
    private readonly Mock<ICurrentAccountReadRepository> _readRepositoryMock;
    private readonly GetTransactionsQueryHandler _handler;

    private readonly Guid _accountId = Guid.NewGuid();
    private const string AccountNumber = "1234-56789";
    private const string HolderName = "John Doe";
    private const decimal Balance = 1500.50m;
    private const string Currency = "BRL";

    public GetTransactionsQueryHandlerTests()
    {
        _readRepositoryMock = new Mock<ICurrentAccountReadRepository>();
        _handler = new GetTransactionsQueryHandler(_readRepositoryMock.Object);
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

    private PagedResult<TransactionDto> CreatePagedTransactions(int page, int pageSize, int totalCount)
    {
        var transactions = new List<TransactionDto>();
        var itemsOnPage = Math.Min(pageSize, totalCount - (page - 1) * pageSize);
        
        for (int i = 0; i < itemsOnPage; i++)
        {
            transactions.Add(new TransactionDto
            {
                Id = (page - 1) * pageSize + i + 1,
                Type = i % 2 == 0 ? "C" : "D",
                Amount = 100.00m + i,
                TransactionDate = DateTime.UtcNow.AddDays(-i),
                Description = $"Transaction {i + 1}"
            });
        }

        return new PagedResult<TransactionDto>
        {
            Items = transactions,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    [Fact]
    public async Task HandleAsync_WithValidAccountId_ShouldReturnTransactionsResult()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(1, 10, 25);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(25);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task HandleAsync_WithValidAccountId_ShouldCallReadRepository()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(1, 10, 5);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        await _handler.HandleAsync(query);

        // Assert
        _readRepositoryMock.Verify(
            r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()),
            Times.Once);
        _readRepositoryMock.Verify(
            r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        var nonExistentAccountId = Guid.NewGuid();
        var query = new GetTransactionsQuery(nonExistentAccountId, 1, 10);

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
        var query = new GetTransactionsQuery(nonExistentAccountId, 1, 10);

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
        var query = new GetTransactionsQuery(Guid.Empty, 1, 10);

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
        var query = new GetTransactionsQuery(Guid.Empty, 1, 10);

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
        var act = () => new GetTransactionsQueryHandler(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("readRepository");
    }

    [Fact]
    public async Task HandleAsync_WithNoTransactions_ShouldReturnEmptyResult()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var emptyResult = PagedResult<TransactionDto>.Empty(1, 10);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_ShouldMapTransactionDtoToTransactionItem()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var transactionDate = DateTime.UtcNow;
        var pagedResult = new PagedResult<TransactionDto>
        {
            Items = new List<TransactionDto>
            {
                new()
                {
                    Id = 1,
                    Type = "C",
                    Amount = 500.00m,
                    TransactionDate = transactionDate,
                    Description = "Deposit"
                }
            },
            TotalCount = 1,
            Page = 1,
            PageSize = 10
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items.Should().HaveCount(1);
        var item = result.Items[0];
        item.Id.Should().Be(1);
        item.Type.Should().Be("C");
        item.Amount.Should().Be(500.00m);
        item.Currency.Should().Be("BRL");
        item.TransactionDate.Should().Be(transactionDate);
        item.Description.Should().Be("Deposit");
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnCorrectCurrency()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(1, 10, 5);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items.Should().AllSatisfy(item => item.Currency.Should().Be("BRL"));
    }

    [Theory]
    [InlineData(1, 10, 25, 3)]
    [InlineData(1, 5, 25, 5)]
    [InlineData(1, 10, 10, 1)]
    [InlineData(1, 10, 1, 1)]
    [InlineData(2, 10, 25, 3)]
    public async Task HandleAsync_WithDifferentPagination_ShouldReturnCorrectTotalPages(
        int page, int pageSize, int totalCount, int expectedTotalPages)
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, page, pageSize);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(page, pageSize, totalCount);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, page, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.TotalPages.Should().Be(expectedTotalPages);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationToken()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(1, 10, 5);
        var cancellationToken = new CancellationToken();

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, cancellationToken))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, cancellationToken))
            .ReturnsAsync(pagedResult);

        // Act
        await _handler.HandleAsync(query, cancellationToken);

        // Assert
        _readRepositoryMock.Verify(
            r => r.GetBalanceAsync(_accountId, cancellationToken),
            Times.Once);
        _readRepositoryMock.Verify(
            r => r.GetTransactionsAsync(_accountId, 1, 10, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithNullDescription_ShouldReturnNullDescription()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = new PagedResult<TransactionDto>
        {
            Items = new List<TransactionDto>
            {
                new()
                {
                    Id = 1,
                    Type = "C",
                    Amount = 500.00m,
                    TransactionDate = DateTime.UtcNow,
                    Description = null
                }
            },
            TotalCount = 1,
            Page = 1,
            PageSize = 10
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items[0].Description.Should().BeNull();
    }

    [Theory]
    [InlineData("C")]
    [InlineData("D")]
    public async Task HandleAsync_WithDifferentTransactionTypes_ShouldReturnCorrectType(string transactionType)
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = new PagedResult<TransactionDto>
        {
            Items = new List<TransactionDto>
            {
                new()
                {
                    Id = 1,
                    Type = transactionType,
                    Amount = 500.00m,
                    TransactionDate = DateTime.UtcNow,
                    Description = "Test"
                }
            },
            TotalCount = 1,
            Page = 1,
            PageSize = 10
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items[0].Type.Should().Be(transactionType);
    }

    [Fact]
    public async Task HandleAsync_WithLargeAmount_ShouldReturnCorrectAmount()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var largeAmount = 999999999.99m;
        var pagedResult = new PagedResult<TransactionDto>
        {
            Items = new List<TransactionDto>
            {
                new()
                {
                    Id = 1,
                    Type = "C",
                    Amount = largeAmount,
                    TransactionDate = DateTime.UtcNow,
                    Description = "Large deposit"
                }
            },
            TotalCount = 1,
            Page = 1,
            PageSize = 10
        };

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items[0].Amount.Should().Be(largeAmount);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnReadOnlyList()
    {
        // Arrange
        var query = new GetTransactionsQuery(_accountId, 1, 10);
        var balanceResult = CreateValidBalanceResult();
        var pagedResult = CreatePagedTransactions(1, 10, 5);

        _readRepositoryMock
            .Setup(r => r.GetBalanceAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balanceResult);

        _readRepositoryMock
            .Setup(r => r.GetTransactionsAsync(_accountId, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.Items.Should().BeAssignableTo<IReadOnlyList<TransactionItem>>();
    }
}
