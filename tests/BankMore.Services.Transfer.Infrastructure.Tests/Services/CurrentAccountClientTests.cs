using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BankMore.Services.Transfer.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RichardSzalay.MockHttp;

namespace BankMore.Services.Transfer.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for the CurrentAccountClient.
/// Tests HTTP communication with the Current Account API.
/// </summary>
/// <remarks>
/// Requirements: 2.5 - Validate accounts by calling the Current_Account_API
/// Requirements: 5.1 - Debit the source account via Current_Account_API
/// Requirements: 5.2 - Credit the destination account via Current_Account_API
/// </remarks>
public class CurrentAccountClientTests
{
    private readonly MockHttpMessageHandler _mockHttp;
    private readonly Mock<ILogger<CurrentAccountClient>> _loggerMock;
    private readonly CurrentAccountClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public CurrentAccountClientTests()
    {
        _mockHttp = new MockHttpMessageHandler();
        _loggerMock = new Mock<ILogger<CurrentAccountClient>>();

        var httpClient = _mockHttp.ToHttpClient();
        httpClient.BaseAddress = new Uri("http://localhost:5001/");

        _client = new CurrentAccountClient(httpClient, _loggerMock.Object);
    }

    #region GetAccountByIdAsync Tests

    [Fact]
    public async Task GetAccountByIdAsync_WithValidAccountId_ReturnsAccountInfo()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var expectedResponse = new
        {
            accountId = accountId,
            accountNumber = "0001-00001",
            name = "John Doe",
            balance = 1000.00m,
            currency = "BRL"
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/{accountId}/balance")
            .Respond("application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.GetAccountByIdAsync(accountId);

        // Assert
        result.Should().NotBeNull();
        result!.AccountId.Should().Be(accountId);
        result.AccountNumber.Should().Be("0001-00001");
        result.Name.Should().Be("John Doe");
        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetAccountByIdAsync_WithNonExistentAccountId_ReturnsNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/{accountId}/balance")
            .Respond(HttpStatusCode.NotFound);

        // Act
        var result = await _client.GetAccountByIdAsync(accountId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAccountByIdAsync_WithServerError_ThrowsException()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/{accountId}/balance")
            .Respond(HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => _client.GetAccountByIdAsync(accountId));
    }

    #endregion

    #region GetAccountByNumberAsync Tests

    [Fact]
    public async Task GetAccountByNumberAsync_WithValidAccountNumber_ReturnsAccountInfo()
    {
        // Arrange
        var accountNumber = "0001-00001";
        var accountId = Guid.NewGuid();
        var expectedResponse = new
        {
            accountId = accountId,
            accountNumber = accountNumber,
            name = "John Doe",
            isActive = true
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond("application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.GetAccountByNumberAsync(accountNumber);

        // Assert
        result.Should().NotBeNull();
        result!.AccountId.Should().Be(accountId);
        result.AccountNumber.Should().Be(accountNumber);
        result.Name.Should().Be("John Doe");
        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetAccountByNumberAsync_WithNonExistentAccountNumber_ReturnsNull()
    {
        // Arrange
        var accountNumber = "9999-99999";

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond(HttpStatusCode.NotFound);

        // Act
        var result = await _client.GetAccountByNumberAsync(accountNumber);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAccountByNumberAsync_WithInactiveAccount_ReturnsAccountInfoWithIsActiveFalse()
    {
        // Arrange
        var accountNumber = "0001-00002";
        var accountId = Guid.NewGuid();
        var expectedResponse = new
        {
            accountId = accountId,
            accountNumber = accountNumber,
            name = "Jane Doe",
            isActive = false
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond("application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.GetAccountByNumberAsync(accountNumber);

        // Assert
        result.Should().NotBeNull();
        result!.IsActive.Should().BeFalse();
    }

    #endregion

    #region GetBalanceAsync Tests

    [Fact]
    public async Task GetBalanceAsync_WithValidAccountId_ReturnsBalance()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var expectedBalance = 1500.50m;
        var expectedResponse = new
        {
            accountId = accountId,
            accountNumber = "0001-00001",
            name = "John Doe",
            balance = expectedBalance,
            currency = "BRL"
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/{accountId}/balance")
            .Respond("application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.GetBalanceAsync(accountId);

        // Assert
        result.Should().Be(expectedBalance);
    }

    [Fact]
    public async Task GetBalanceAsync_WithNonExistentAccount_ThrowsException()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/{accountId}/balance")
            .Respond(HttpStatusCode.NotFound);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => _client.GetBalanceAsync(accountId));
    }

    #endregion

    #region DebitAccountAsync Tests

    [Fact]
    public async Task DebitAccountAsync_WithValidRequest_ReturnsTrue()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = Guid.NewGuid().ToString();
        var expectedResponse = new
        {
            transactionId = 1,
            newBalance = 900.00m,
            currency = "BRL",
            transactionDate = DateTime.UtcNow
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .Respond(HttpStatusCode.Created, "application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.DebitAccountAsync(accountId, amount, requestId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DebitAccountAsync_WithInsufficientFunds_ReturnsFalse()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = 10000.00m;
        var requestId = Guid.NewGuid().ToString();
        var errorResponse = new
        {
            type = "INSUFFICIENT_FUNDS",
            message = "Insufficient funds for this transaction"
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .Respond(HttpStatusCode.BadRequest, "application/json", JsonSerializer.Serialize(errorResponse, JsonOptions));

        // Act
        var result = await _client.DebitAccountAsync(accountId, amount, requestId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DebitAccountAsync_WithServerError_ThrowsException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = Guid.NewGuid().ToString();

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .Respond(HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => _client.DebitAccountAsync(accountId, amount, requestId));
    }

    #endregion

    #region CreditAccountAsync Tests

    [Fact]
    public async Task CreditAccountAsync_WithValidRequest_ReturnsTrue()
    {
        // Arrange
        var accountNumber = "0001-00002";
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = Guid.NewGuid().ToString();

        // Mock the account lookup
        var accountLookupResponse = new
        {
            accountId = accountId,
            accountNumber = accountNumber,
            name = "Jane Doe",
            isActive = true
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond("application/json", JsonSerializer.Serialize(accountLookupResponse, JsonOptions));

        // Mock the credit transaction
        var transactionResponse = new
        {
            transactionId = 1,
            newBalance = 1100.00m,
            currency = "BRL",
            transactionDate = DateTime.UtcNow
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .Respond(HttpStatusCode.Created, "application/json", JsonSerializer.Serialize(transactionResponse, JsonOptions));

        // Act
        var result = await _client.CreditAccountAsync(accountNumber, amount, requestId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task CreditAccountAsync_WithNonExistentAccount_ReturnsFalse()
    {
        // Arrange
        var accountNumber = "9999-99999";
        var amount = 100.00m;
        var requestId = Guid.NewGuid().ToString();

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond(HttpStatusCode.NotFound);

        // Act
        var result = await _client.CreditAccountAsync(accountNumber, amount, requestId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreditAccountAsync_WithTransactionFailure_ReturnsFalse()
    {
        // Arrange
        var accountNumber = "0001-00002";
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = Guid.NewGuid().ToString();

        // Mock the account lookup
        var accountLookupResponse = new
        {
            accountId = accountId,
            accountNumber = accountNumber,
            name = "Jane Doe",
            isActive = true
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond("application/json", JsonSerializer.Serialize(accountLookupResponse, JsonOptions));

        // Mock the credit transaction failure
        var errorResponse = new
        {
            type = "INVALID_ACCOUNT",
            message = "Account is inactive"
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .Respond(HttpStatusCode.BadRequest, "application/json", JsonSerializer.Serialize(errorResponse, JsonOptions));

        // Act
        var result = await _client.CreditAccountAsync(accountNumber, amount, requestId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Idempotency Header Tests

    [Fact]
    public async Task DebitAccountAsync_ShouldIncludeIdempotencyHeader()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = "test-request-123";
        var expectedResponse = new
        {
            transactionId = 1,
            newBalance = 900.00m,
            currency = "BRL",
            transactionDate = DateTime.UtcNow
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .WithHeaders("X-Idempotency-Key", $"debit-{requestId}")
            .Respond(HttpStatusCode.Created, "application/json", JsonSerializer.Serialize(expectedResponse, JsonOptions));

        // Act
        var result = await _client.DebitAccountAsync(accountId, amount, requestId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task CreditAccountAsync_ShouldIncludeIdempotencyHeader()
    {
        // Arrange
        var accountNumber = "0001-00002";
        var accountId = Guid.NewGuid();
        var amount = 100.00m;
        var requestId = "test-request-456";

        // Mock the account lookup
        var accountLookupResponse = new
        {
            accountId = accountId,
            accountNumber = accountNumber,
            name = "Jane Doe",
            isActive = true
        };

        _mockHttp.When($"http://localhost:5001/api/v1/accounts/by-number/{accountNumber}")
            .Respond("application/json", JsonSerializer.Serialize(accountLookupResponse, JsonOptions));

        // Mock the credit transaction with idempotency header check
        var transactionResponse = new
        {
            transactionId = 1,
            newBalance = 1100.00m,
            currency = "BRL",
            transactionDate = DateTime.UtcNow
        };

        _mockHttp.When(HttpMethod.Post, $"http://localhost:5001/api/v1/accounts/{accountId}/transactions")
            .WithHeaders("X-Idempotency-Key", $"credit-{requestId}")
            .Respond(HttpStatusCode.Created, "application/json", JsonSerializer.Serialize(transactionResponse, JsonOptions));

        // Act
        var result = await _client.CreditAccountAsync(accountNumber, amount, requestId);

        // Assert
        result.Should().BeTrue();
    }

    #endregion
}
