using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.API.Controllers;
using BankMore.Services.CurrentAccount.API.Controllers.DTOs;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging;
using Moq;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.API.Tests.Controllers;

/// <summary>
/// Unit tests for the AccountsController.
/// Tests all endpoints, HAL link generation, and proper HTTP status codes.
/// </summary>
public class AccountsControllerTests
{
    private readonly Mock<ICommandHandler<CreateAccountCommand, CreateAccountResult>> _createAccountHandlerMock;
    private readonly Mock<ICommandHandler<LoginCommand, LoginResult>> _loginHandlerMock;
    private readonly Mock<ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult>> _executeTransactionHandlerMock;
    private readonly Mock<IQueryHandler<GetBalanceQuery, GetBalanceResult>> _getBalanceHandlerMock;
    private readonly Mock<IQueryHandler<GetTransactionsQuery, GetTransactionsResult>> _getTransactionsHandlerMock;
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly Mock<IDataExportService> _dataExportServiceMock;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly Mock<ILogger<AccountsController>> _loggerMock;
    private readonly AccountsController _controller;

    // Test data constants
    private static readonly Guid TestAccountId = Guid.NewGuid();
    private const string TestAccountNumber = "1234-56789";
    private const string TestName = "John Doe";
    private const string ValidCpf = "12345678909";
    private const string TestPassword = "SecurePassword123!";

    public AccountsControllerTests()
    {
        _createAccountHandlerMock = new Mock<ICommandHandler<CreateAccountCommand, CreateAccountResult>>();
        _loginHandlerMock = new Mock<ICommandHandler<LoginCommand, LoginResult>>();
        _executeTransactionHandlerMock = new Mock<ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult>>();
        _getBalanceHandlerMock = new Mock<IQueryHandler<GetBalanceQuery, GetBalanceResult>>();
        _getTransactionsHandlerMock = new Mock<IQueryHandler<GetTransactionsQuery, GetTransactionsResult>>();
        _accountRepositoryMock = new Mock<ICurrentAccountRepository>();
        _dataExportServiceMock = new Mock<IDataExportService>();
        _auditServiceMock = new Mock<IAuditService>();
        _loggerMock = new Mock<ILogger<AccountsController>>();

        _controller = new AccountsController(
            _createAccountHandlerMock.Object,
            _loginHandlerMock.Object,
            _executeTransactionHandlerMock.Object,
            _getBalanceHandlerMock.Object,
            _getTransactionsHandlerMock.Object,
            _accountRepositoryMock.Object,
            _dataExportServiceMock.Object,
            _auditServiceMock.Object,
            _loggerMock.Object);

        // Setup HttpContext for controller
        SetupHttpContext();
    }

    private void SetupHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.1");
        httpContext.Request.Headers["X-Idempotency-Key"] = Guid.NewGuid().ToString();

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>()))
            .Returns((UrlActionContext context) => $"/api/v1/accounts/{TestAccountId}/{context.Action?.ToLower()}");

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        _controller.Url = urlHelper.Object;
    }

    #region CreateAccount Tests

    [Fact]
    public async Task CreateAccount_WithValidData_ShouldReturn201Created()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Document = ValidCpf,
            Name = TestName,
            Password = TestPassword
        };

        var result = new CreateAccountResult(TestAccountId, TestAccountNumber);
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.CreateAccount(request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        createdResult.StatusCode.Should().Be(StatusCodes.Status201Created);
    }

    [Fact]
    public async Task CreateAccount_WithValidData_ShouldReturnAccountResponse()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Document = ValidCpf,
            Name = TestName,
            Password = TestPassword
        };

        var result = new CreateAccountResult(TestAccountId, TestAccountNumber);
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.CreateAccount(request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        var response = createdResult.Value.Should().BeOfType<AccountResponse>().Subject;
        response.AccountId.Should().Be(TestAccountId);
        response.AccountNumber.Should().Be(TestAccountNumber);
    }

    [Fact]
    public async Task CreateAccount_ShouldIncludeHalLinks()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Document = ValidCpf,
            Name = TestName,
            Password = TestPassword
        };

        var result = new CreateAccountResult(TestAccountId, TestAccountNumber);
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.CreateAccount(request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        var response = createdResult.Value.Should().BeOfType<AccountResponse>().Subject;

        response.Links.Should().ContainKey("self");
        response.Links.Should().ContainKey("balance");
        response.Links.Should().ContainKey("transactions");
        response.Links.Should().ContainKey("deposit");
        response.Links.Should().ContainKey("deactivate");
        response.Links.Should().ContainKey("export-data");
    }

    [Fact]
    public async Task CreateAccount_ShouldIncludeLocationHeader()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Document = ValidCpf,
            Name = TestName,
            Password = TestPassword
        };

        var result = new CreateAccountResult(TestAccountId, TestAccountNumber);
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.CreateAccount(request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        createdResult.Location.Should().NotBeNullOrEmpty();
    }

    #endregion

    #region Login Tests

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200Ok()
    {
        // Arrange
        var request = new LoginRequest
        {
            Document = ValidCpf,
            Password = TestPassword
        };

        var result = new LoginResult("access_token", "refresh_token", 3600, TestAccountId);
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnTokens()
    {
        // Arrange
        var request = new LoginRequest
        {
            Document = ValidCpf,
            Password = TestPassword
        };

        var result = new LoginResult("access_token", "refresh_token", 3600, TestAccountId);
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;
        response.AccessToken.Should().Be("access_token");
        response.RefreshToken.Should().Be("refresh_token");
        response.ExpiresIn.Should().Be(3600);
        response.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task Login_ShouldIncludeHalLinks()
    {
        // Arrange
        var request = new LoginRequest
        {
            Document = ValidCpf,
            Password = TestPassword
        };

        var result = new LoginResult("access_token", "refresh_token", 3600, TestAccountId);
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;

        response.Links.Should().ContainKey("self");
        response.Links.Should().ContainKey("account");
        response.Links.Should().ContainKey("refresh");
    }

    #endregion

    #region GetBalance Tests

    [Fact]
    public async Task GetBalance_WithValidAccountId_ShouldReturn200Ok()
    {
        // Arrange
        var result = new GetBalanceResult(TestAccountId, TestAccountNumber, TestName, 1000.00m, "BRL", null);
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetBalance(TestAccountId, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task GetBalance_ShouldReturnBalanceResponse()
    {
        // Arrange
        var result = new GetBalanceResult(TestAccountId, TestAccountNumber, TestName, 1000.00m, "BRL", null);
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetBalance(TestAccountId, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<BalanceResponse>().Subject;
        response.AccountId.Should().Be(TestAccountId);
        response.AccountNumber.Should().Be(TestAccountNumber);
        response.Name.Should().Be(TestName);
        response.Balance.Should().Be(1000.00m);
        response.Currency.Should().Be("BRL");
    }

    [Fact]
    public async Task GetBalance_ShouldIncludeHalLinks()
    {
        // Arrange
        var result = new GetBalanceResult(TestAccountId, TestAccountNumber, TestName, 1000.00m, "BRL", null);
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetBalance(TestAccountId, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<BalanceResponse>().Subject;

        response.Links.Should().ContainKey("self");
        response.Links.Should().ContainKey("account");
        response.Links.Should().ContainKey("transactions");
        response.Links.Should().ContainKey("deposit");
        response.Links.Should().ContainKey("withdraw");
        response.Links.Should().ContainKey("transfer");
    }

    #endregion

    #region ExecuteTransaction Tests

    [Fact]
    public async Task ExecuteTransaction_WithValidData_ShouldReturn201Created()
    {
        // Arrange
        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m,
            Description = "Test deposit"
        };

        var result = new ExecuteTransactionResult(1, 1100.00m, DateTime.UtcNow);
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.ExecuteTransaction(TestAccountId, request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        createdResult.StatusCode.Should().Be(StatusCodes.Status201Created);
    }

    [Fact]
    public async Task ExecuteTransaction_ShouldReturnTransactionResponse()
    {
        // Arrange
        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m,
            Description = "Test deposit"
        };

        var transactionDate = DateTime.UtcNow;
        var result = new ExecuteTransactionResult(1, 1100.00m, transactionDate);
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.ExecuteTransaction(TestAccountId, request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        var response = createdResult.Value.Should().BeOfType<TransactionResponse>().Subject;
        response.TransactionId.Should().Be(1);
        response.NewBalance.Should().Be(1100.00m);
        response.Currency.Should().Be("BRL");
    }

    [Fact]
    public async Task ExecuteTransaction_ShouldIncludeHalLinks()
    {
        // Arrange
        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m
        };

        var result = new ExecuteTransactionResult(1, 1100.00m, DateTime.UtcNow);
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.ExecuteTransaction(TestAccountId, request, CancellationToken.None);

        // Assert
        var createdResult = actionResult.Should().BeOfType<CreatedResult>().Subject;
        var response = createdResult.Value.Should().BeOfType<TransactionResponse>().Subject;

        response.Links.Should().ContainKey("self");
        response.Links.Should().ContainKey("account");
        response.Links.Should().ContainKey("balance");
        response.Links.Should().ContainKey("transactions");
    }

    #endregion

    #region GetTransactions Tests

    [Fact]
    public async Task GetTransactions_WithValidAccountId_ShouldReturn200Ok()
    {
        // Arrange
        var items = new List<TransactionItem>
        {
            new(1, "C", 100.00m, "BRL", DateTime.UtcNow, "Deposit")
        };
        var result = new GetTransactionsResult(items.AsReadOnly(), 1, 1, 20, 1);
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetTransactions(TestAccountId, 1, 20, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task GetTransactions_ShouldReturnPaginatedResponse()
    {
        // Arrange
        var items = new List<TransactionItem>
        {
            new(1, "C", 100.00m, "BRL", DateTime.UtcNow, "Deposit"),
            new(2, "D", 50.00m, "BRL", DateTime.UtcNow, "Withdrawal")
        };
        var result = new GetTransactionsResult(items.AsReadOnly(), 2, 1, 20, 1);
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetTransactions(TestAccountId, 1, 20, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<TransactionsListResponse>().Subject;
        response.Page.Should().Be(1);
        response.PageSize.Should().Be(20);
        response.TotalCount.Should().Be(2);
        response.TotalPages.Should().Be(1);
        response.Embedded.Transactions.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetTransactions_ShouldIncludePaginationLinks()
    {
        // Arrange
        var items = new List<TransactionItem>();
        var result = new GetTransactionsResult(items.AsReadOnly(), 100, 2, 20, 5);
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetTransactions(TestAccountId, 2, 20, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<TransactionsListResponse>().Subject;

        response.Links.Should().ContainKey("self");
        response.Links.Should().ContainKey("first");
        response.Links.Should().ContainKey("last");
        response.Links.Should().ContainKey("previous");
        response.Links.Should().ContainKey("next");
    }

    [Fact]
    public async Task GetTransactions_FirstPage_ShouldNotIncludePreviousLink()
    {
        // Arrange
        var items = new List<TransactionItem>();
        var result = new GetTransactionsResult(items.AsReadOnly(), 100, 1, 20, 5);
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetTransactions(TestAccountId, 1, 20, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<TransactionsListResponse>().Subject;

        response.Links.Should().NotContainKey("previous");
        response.Links.Should().ContainKey("next");
    }

    [Fact]
    public async Task GetTransactions_LastPage_ShouldNotIncludeNextLink()
    {
        // Arrange
        var items = new List<TransactionItem>();
        var result = new GetTransactionsResult(items.AsReadOnly(), 100, 5, 20, 5);
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = await _controller.GetTransactions(TestAccountId, 5, 20, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<TransactionsListResponse>().Subject;

        response.Links.Should().ContainKey("previous");
        response.Links.Should().NotContainKey("next");
    }

    #endregion

    #region DeactivateAccount Tests

    [Fact]
    public async Task DeactivateAccount_WithValidAccountId_ShouldReturn204NoContent()
    {
        // Arrange
        var account = CreateTestAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var actionResult = await _controller.DeactivateAccount(TestAccountId, CancellationToken.None);

        // Assert
        var noContentResult = actionResult.Should().BeOfType<NoContentResult>().Subject;
        noContentResult.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task DeactivateAccount_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountEntity?)null);

        // Act
        var act = () => _controller.DeactivateAccount(TestAccountId, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Account not found");
    }

    [Fact]
    public async Task DeactivateAccount_ShouldCallRepositoryUpdate()
    {
        // Arrange
        var account = CreateTestAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        await _controller.DeactivateAccount(TestAccountId, CancellationToken.None);

        // Assert
        _accountRepositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<CurrentAccountEntity>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ExportData Tests

    [Fact]
    public async Task ExportData_WithValidAccountId_ShouldReturn200Ok()
    {
        // Arrange
        var exportResult = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = TestAccountId,
                AccountNumber = TestAccountNumber,
                Name = TestName,
                Document = "123***09",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            Transactions = [],
            Consents = []
        };

        _dataExportServiceMock
            .Setup(s => s.ExportAccountDataAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exportResult);

        // Act
        var actionResult = await _controller.ExportData(TestAccountId, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task ExportData_ShouldReturnDataExportResult()
    {
        // Arrange
        var exportResult = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = TestAccountId,
                AccountNumber = TestAccountNumber,
                Name = TestName,
                Document = "123***09",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            Transactions = [],
            Consents = []
        };

        _dataExportServiceMock
            .Setup(s => s.ExportAccountDataAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exportResult);

        // Act
        var actionResult = await _controller.ExportData(TestAccountId, CancellationToken.None);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<DataExportResult>().Subject;
        response.Account.AccountId.Should().Be(TestAccountId);
        response.Account.Document.Should().Contain("***");
    }

    #endregion

    #region DeleteAccount Tests

    [Fact]
    public async Task DeleteAccount_WithValidAccountId_ShouldReturn204NoContent()
    {
        // Arrange
        var account = CreateTestAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var actionResult = await _controller.DeleteAccount(TestAccountId, CancellationToken.None);

        // Assert
        var noContentResult = actionResult.Should().BeOfType<NoContentResult>().Subject;
        noContentResult.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task DeleteAccount_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountEntity?)null);

        // Act
        var act = () => _controller.DeleteAccount(TestAccountId, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Account not found");
    }

    [Fact]
    public async Task DeleteAccount_ShouldCallAnonymizeAndUpdate()
    {
        // Arrange
        var account = CreateTestAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(TestAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        await _controller.DeleteAccount(TestAccountId, CancellationToken.None);

        // Assert
        _accountRepositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<CurrentAccountEntity>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Helper Methods

    private static CurrentAccountEntity CreateTestAccount()
    {
        var document = BankMore.Services.CurrentAccount.Domain.ValueObjects.Document.Create(ValidCpf);
        return CurrentAccountEntity.Create(TestName, document, "hashed_password");
    }

    #endregion
}
