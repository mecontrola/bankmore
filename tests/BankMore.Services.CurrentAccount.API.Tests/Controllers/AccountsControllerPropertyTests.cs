using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.API.Controllers;
using BankMore.Services.CurrentAccount.API.Controllers.DTOs;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.HAL;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging;
using Moq;

namespace BankMore.Services.CurrentAccount.API.Tests.Controllers;

/// <summary>
/// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
/// **Validates: Requirements 8.1, 8.2, 8.3, 8.4**
/// 
/// Property 18: HAL Links in API Responses
/// *For any* account creation response, it should contain HAL links for: self, balance, transactions, 
/// deposit, deactivate, and export-data. *For any* balance query response, it should contain HAL links 
/// for: self, account, transactions, deposit, withdraw, and transfer.
/// </summary>
public class AccountsControllerPropertyTests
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

    // Valid HTTP methods for HAL links
    private static readonly string[] ValidHttpMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public AccountsControllerPropertyTests()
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
    }

    private AccountsController CreateController()
    {
        var controller = new AccountsController(
            _createAccountHandlerMock.Object,
            _loginHandlerMock.Object,
            _executeTransactionHandlerMock.Object,
            _getBalanceHandlerMock.Object,
            _getTransactionsHandlerMock.Object,
            _accountRepositoryMock.Object,
            _dataExportServiceMock.Object,
            _auditServiceMock.Object,
            _loggerMock.Object);

        // Setup HttpContext
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.1");
        httpContext.Request.Headers["X-Idempotency-Key"] = Guid.NewGuid().ToString();

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>()))
            .Returns((UrlActionContext context) => $"/api/v1/accounts/{Guid.NewGuid()}/{context.Action?.ToLower()}");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        controller.Url = urlHelper.Object;

        return controller;
    }

    #region Property 18: Account Creation Response HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.1**
    /// 
    /// For any account creation response, it should contain HAL links for: 
    /// self, balance, transactions, deposit, deactivate, and export-data.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AccountCreation_ShouldIncludeAllRequiredHalLinks(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new CreateAccountResult(accountId, accountNumber);
        
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new CreateAccountRequest
        {
            Document = "12345678909",
            Name = "Test User",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.CreateAccount(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not AccountResponse response)
            return false;

        var requiredLinks = new[] { "self", "balance", "transactions", "deposit", "deactivate", "export-data" };
        return requiredLinks.All(link => response.Links.ContainsKey(link));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.1**
    /// 
    /// For any account creation response, all HAL links should have valid href format 
    /// (starts with /api/v1/).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AccountCreation_AllHalLinks_ShouldHaveValidHrefFormat(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new CreateAccountResult(accountId, accountNumber);
        
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new CreateAccountRequest
        {
            Document = "12345678909",
            Name = "Test User",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.CreateAccount(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not AccountResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Href) && link.Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.1**
    /// 
    /// For any account creation response, all HAL links should have valid HTTP methods.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AccountCreation_AllHalLinks_ShouldHaveValidHttpMethod(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new CreateAccountResult(accountId, accountNumber);
        
        _createAccountHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new CreateAccountRequest
        {
            Document = "12345678909",
            Name = "Test User",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.CreateAccount(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not AccountResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Method) && ValidHttpMethods.Contains(link.Method));
    }

    #endregion

    #region Property 18: Login Response HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.3**
    /// 
    /// For any login response, it should contain HAL links for: self, account, and refresh.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Login_ShouldIncludeAllRequiredHalLinks(Guid accountId, PositiveInt expiresIn)
    {
        // Arrange
        var controller = CreateController();
        var result = new LoginResult("access_token", "refresh_token", expiresIn.Get, accountId);
        
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new LoginRequest
        {
            Document = "12345678909",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.Login(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not LoginResponse response)
            return false;

        var requiredLinks = new[] { "self", "account", "refresh" };
        return requiredLinks.All(link => response.Links.ContainsKey(link));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.3**
    /// 
    /// For any login response, all HAL links should have valid href format (starts with /api/v1/).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Login_AllHalLinks_ShouldHaveValidHrefFormat(Guid accountId, PositiveInt expiresIn)
    {
        // Arrange
        var controller = CreateController();
        var result = new LoginResult("access_token", "refresh_token", expiresIn.Get, accountId);
        
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new LoginRequest
        {
            Document = "12345678909",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.Login(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not LoginResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Href) && link.Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.3**
    /// 
    /// For any login response, all HAL links should have valid HTTP methods.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Login_AllHalLinks_ShouldHaveValidHttpMethod(Guid accountId, PositiveInt expiresIn)
    {
        // Arrange
        var controller = CreateController();
        var result = new LoginResult("access_token", "refresh_token", expiresIn.Get, accountId);
        
        _loginHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new LoginRequest
        {
            Document = "12345678909",
            Password = "SecurePassword123!"
        };

        // Act
        var actionResult = controller.Login(request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not LoginResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Method) && ValidHttpMethods.Contains(link.Method));
    }

    #endregion

    #region Property 18: Balance Response HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.2**
    /// 
    /// For any balance response, it should contain HAL links for: 
    /// self, account, transactions, deposit, withdraw, and transfer.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_ShouldIncludeAllRequiredHalLinks(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not BalanceResponse response)
            return false;

        var requiredLinks = new[] { "self", "account", "transactions", "deposit", "withdraw", "transfer" };
        return requiredLinks.All(link => response.Links.ContainsKey(link));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.2**
    /// 
    /// For any balance response, all HAL links should have valid href format (starts with /api/v1/).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AllHalLinks_ShouldHaveValidHrefFormat(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not BalanceResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Href) && link.Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.2**
    /// 
    /// For any balance response, all HAL links should have valid HTTP methods.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AllHalLinks_ShouldHaveValidHttpMethod(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not BalanceResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Method) && ValidHttpMethods.Contains(link.Method));
    }

    #endregion

    #region Property 18: Transaction Response HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction response, it should contain HAL links for: 
    /// self, account, balance, and transactions.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transaction_ShouldIncludeAllRequiredHalLinks(Guid accountId, PositiveInt transactionId, decimal newBalance)
    {
        // Arrange
        var controller = CreateController();
        var result = new ExecuteTransactionResult(transactionId.Get, newBalance, DateTime.UtcNow);
        
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m,
            Description = "Test deposit"
        };

        // Act
        var actionResult = controller.ExecuteTransaction(accountId, request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not TransactionResponse response)
            return false;

        var requiredLinks = new[] { "self", "account", "balance", "transactions" };
        return requiredLinks.All(link => response.Links.ContainsKey(link));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction response, all HAL links should have valid href format (starts with /api/v1/).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transaction_AllHalLinks_ShouldHaveValidHrefFormat(Guid accountId, PositiveInt transactionId, decimal newBalance)
    {
        // Arrange
        var controller = CreateController();
        var result = new ExecuteTransactionResult(transactionId.Get, newBalance, DateTime.UtcNow);
        
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m
        };

        // Act
        var actionResult = controller.ExecuteTransaction(accountId, request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not TransactionResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Href) && link.Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction response, all HAL links should have valid HTTP methods.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transaction_AllHalLinks_ShouldHaveValidHttpMethod(Guid accountId, PositiveInt transactionId, decimal newBalance)
    {
        // Arrange
        var controller = CreateController();
        var result = new ExecuteTransactionResult(transactionId.Get, newBalance, DateTime.UtcNow);
        
        _executeTransactionHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ExecuteTransactionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var request = new ExecuteTransactionRequest
        {
            Type = "Credit",
            Amount = 100.00m
        };

        // Act
        var actionResult = controller.ExecuteTransaction(accountId, request, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not CreatedResult createdResult)
            return false;

        if (createdResult.Value is not TransactionResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Method) && ValidHttpMethods.Contains(link.Method));
    }

    #endregion

    #region Property 18: Transaction List Response HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response, it should contain HAL links for: self, first, and last.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_ShouldIncludeRequiredPaginationLinks(Guid accountId, PositiveInt totalCount)
    {
        // Arrange
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(1, (totalCount.Get + 19) / 20); // Assuming pageSize of 20
        var result = new GetTransactionsResult(items, totalCount.Get, 1, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        var requiredLinks = new[] { "self", "first", "last" };
        return requiredLinks.All(link => response.Links.ContainsKey(link));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response on a middle page, it should include previous and next links.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_MiddlePage_ShouldIncludePreviousAndNextLinks(Guid accountId, byte pageOffset)
    {
        // Arrange - Ensure we have at least 3 pages and we're on a middle page
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(3, (pageOffset % 10) + 3); // 3 to 12 pages
        var currentPage = 2; // Always middle page for this test
        var result = new GetTransactionsResult(items, totalPages * 20, currentPage, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, currentPage, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        return response.Links.ContainsKey("previous") && response.Links.ContainsKey("next");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response on the first page, it should NOT include a previous link.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_FirstPage_ShouldNotIncludePreviousLink(Guid accountId, PositiveInt totalCount)
    {
        // Arrange
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(1, (totalCount.Get + 19) / 20);
        var result = new GetTransactionsResult(items, totalCount.Get, 1, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        return !response.Links.ContainsKey("previous");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response on the last page, it should NOT include a next link.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_LastPage_ShouldNotIncludeNextLink(Guid accountId, byte pageCount)
    {
        // Arrange
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(1, (pageCount % 10) + 1); // 1 to 10 pages
        var result = new GetTransactionsResult(items, totalPages * 20, totalPages, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, totalPages, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        return !response.Links.ContainsKey("next");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response, all HAL links should have valid href format (starts with /api/v1/).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_AllHalLinks_ShouldHaveValidHrefFormat(Guid accountId, PositiveInt totalCount)
    {
        // Arrange
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(1, (totalCount.Get + 19) / 20);
        var result = new GetTransactionsResult(items, totalCount.Get, 1, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Href) && link.Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response, all HAL links should have valid HTTP methods.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransactionList_AllHalLinks_ShouldHaveValidHttpMethod(Guid accountId, PositiveInt totalCount)
    {
        // Arrange
        var controller = CreateController();
        var items = new List<TransactionItem>().AsReadOnly();
        var totalPages = Math.Max(1, (totalCount.Get + 19) / 20);
        var result = new GetTransactionsResult(items, totalCount.Get, 1, 20, totalPages);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        return response.Links.Values.All(link => 
            !string.IsNullOrEmpty(link.Method) && ValidHttpMethods.Contains(link.Method));
    }

    #endregion

    #region Property 18: Embedded Transaction Items HAL Links

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response with embedded transactions, each transaction item 
    /// should have a self link with valid href format.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool TransactionList_EmbeddedItems_ShouldHaveSelfLinks(Guid accountId, byte transactionCount)
    {
        // Arrange - Create 1 to 5 transactions
        var controller = CreateController();
        var count = Math.Max(1, Math.Min(5, transactionCount % 5 + 1));
        var items = Enumerable.Range(1, count)
            .Select(i => new TransactionItem(i, "C", 100.00m * i, "BRL", DateTime.UtcNow.AddDays(-i), $"Transaction {i}"))
            .ToList()
            .AsReadOnly();
        
        var result = new GetTransactionsResult(items, count, 1, 20, 1);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        // All embedded transactions should have a self link with valid href
        return response.Embedded.Transactions.All(t => 
            t.Links.ContainsKey("self") && 
            !string.IsNullOrEmpty(t.Links["self"].Href) &&
            t.Links["self"].Href.StartsWith("/api/v1/"));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 18: HAL Links in API Responses
    /// **Validates: Requirements 8.4**
    /// 
    /// For any transaction list response with embedded transactions, each transaction item's 
    /// self link should have a valid HTTP method (GET).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool TransactionList_EmbeddedItems_SelfLink_ShouldHaveGetMethod(Guid accountId, byte transactionCount)
    {
        // Arrange - Create 1 to 5 transactions
        var controller = CreateController();
        var count = Math.Max(1, Math.Min(5, transactionCount % 5 + 1));
        var items = Enumerable.Range(1, count)
            .Select(i => new TransactionItem(i, "C", 100.00m * i, "BRL", DateTime.UtcNow.AddDays(-i), $"Transaction {i}"))
            .ToList()
            .AsReadOnly();
        
        var result = new GetTransactionsResult(items, count, 1, 20, 1);
        
        _getTransactionsHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Act
        var actionResult = controller.GetTransactions(accountId, 1, 20, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult okResult)
            return false;

        if (okResult.Value is not TransactionsListResponse response)
            return false;

        // All embedded transactions' self links should have GET method
        return response.Embedded.Transactions.All(t => 
            t.Links.ContainsKey("self") && 
            t.Links["self"].Method == "GET");
    }

    #endregion

    #region Property 25: Personal Data Access Logging

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any access to personal data (account details, data export), an audit log entry 
    /// should be created recording the access with appropriate action type.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GetBalance_ShouldLogPersonalDataAccess(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        // Reset mock to track calls
        _auditServiceMock.Reset();

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult)
            return false;

        // Verify audit service was called with READ_BALANCE action
        _auditServiceMock.Verify(
            s => s.CreateAndLogAsync(
                "READ_BALANCE",
                "CurrentAccount",
                accountId.ToString(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        return true;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any access to personal data via balance endpoint, the audit log should record 
    /// the correct entity type (CurrentAccount).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GetBalance_AuditLog_ShouldRecordCorrectEntityType(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        string? capturedEntityType = null;
        _auditServiceMock
            .Setup(s => s.CreateAndLogAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityType = entityType;
                })
            .Returns(Task.FromResult<BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities.AuditLog>(null!));

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        return actionResult is OkObjectResult && capturedEntityType == "CurrentAccount";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any access to personal data via balance endpoint, the audit log should record 
    /// the correct entity ID (account ID).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GetBalance_AuditLog_ShouldRecordCorrectEntityId(Guid accountId, decimal balance)
    {
        // Arrange
        var controller = CreateController();
        var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
        var result = new GetBalanceResult(accountId, accountNumber, "Test User", balance, "BRL", null);
        
        _getBalanceHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        string? capturedEntityId = null;
        _auditServiceMock
            .Setup(s => s.CreateAndLogAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityId = entityId;
                })
            .Returns(Task.FromResult<BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities.AuditLog>(null!));

        // Act
        var actionResult = controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        return actionResult is OkObjectResult && capturedEntityId == accountId.ToString();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any data export request, an audit log entry should be created with EXPORT_DATA action.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ExportData_ShouldLogPersonalDataAccess(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var exportResult = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = accountId,
                AccountNumber = "1234-56789",
                Name = "Test User",
                Document = "123***09",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            },
            Transactions = new List<ExportedTransaction>(),
            Consents = new List<ExportedConsent>()
        };
        
        _dataExportServiceMock
            .Setup(s => s.ExportAccountDataAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exportResult);

        // Reset mock to track calls
        _auditServiceMock.Reset();

        // Act
        var actionResult = controller.ExportData(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        if (actionResult is not OkObjectResult)
            return false;

        // Verify audit service was called with EXPORT_DATA action
        _auditServiceMock.Verify(
            s => s.CreateAndLogAsync(
                "EXPORT_DATA",
                "CurrentAccount",
                accountId.ToString(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        return true;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any data export request, the audit log should record the correct entity type (CurrentAccount).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ExportData_AuditLog_ShouldRecordCorrectEntityType(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var exportResult = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = accountId,
                AccountNumber = "1234-56789",
                Name = "Test User",
                Document = "123***09",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            },
            Transactions = new List<ExportedTransaction>(),
            Consents = new List<ExportedConsent>()
        };
        
        _dataExportServiceMock
            .Setup(s => s.ExportAccountDataAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exportResult);

        string? capturedEntityType = null;
        _auditServiceMock
            .Setup(s => s.CreateAndLogAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityType = entityType;
                })
            .Returns(Task.FromResult<BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities.AuditLog>(null!));

        // Act
        var actionResult = controller.ExportData(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        return actionResult is OkObjectResult && capturedEntityType == "CurrentAccount";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any data export request, the audit log should record the correct entity ID (account ID).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ExportData_AuditLog_ShouldRecordCorrectEntityId(Guid accountId)
    {
        // Arrange
        var controller = CreateController();
        var exportResult = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = accountId,
                AccountNumber = "1234-56789",
                Name = "Test User",
                Document = "123***09",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            },
            Transactions = new List<ExportedTransaction>(),
            Consents = new List<ExportedConsent>()
        };
        
        _dataExportServiceMock
            .Setup(s => s.ExportAccountDataAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exportResult);

        string? capturedEntityId = null;
        _auditServiceMock
            .Setup(s => s.CreateAndLogAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityId = entityId;
                })
            .Returns(Task.FromResult<BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities.AuditLog>(null!));

        // Act
        var actionResult = controller.ExportData(accountId, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        return actionResult is OkObjectResult && capturedEntityId == accountId.ToString();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 25: Personal Data Access Logging
    /// **Validates: Requirements 12.6**
    /// 
    /// For any personal data access, the audit log action type should be appropriate 
    /// for the type of access (READ_BALANCE for balance, EXPORT_DATA for export).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PersonalDataAccess_ShouldUseAppropriateActionType(Guid accountId, bool isExportRequest)
    {
        // Arrange
        var controller = CreateController();
        string? capturedAction = null;

        _auditServiceMock
            .Setup(s => s.CreateAndLogAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedAction = action;
                })
            .Returns(Task.FromResult<BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities.AuditLog>(null!));

        if (isExportRequest)
        {
            var exportResult = new DataExportResult
            {
                FormatVersion = "1.0",
                ExportTimestamp = DateTime.UtcNow,
                Account = new ExportedAccountInfo
                {
                    AccountId = accountId,
                    AccountNumber = "1234-56789",
                    Name = "Test User",
                    Document = "123***09",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-30)
                },
                Transactions = new List<ExportedTransaction>(),
                Consents = new List<ExportedConsent>()
            };
            
            _dataExportServiceMock
                .Setup(s => s.ExportAccountDataAsync(accountId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(exportResult);

            // Act
            controller.ExportData(accountId, CancellationToken.None).GetAwaiter().GetResult();

            // Assert - Export should use EXPORT_DATA action
            return capturedAction == "EXPORT_DATA";
        }
        else
        {
            var accountNumber = $"{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";
            var result = new GetBalanceResult(accountId, accountNumber, "Test User", 1000m, "BRL", null);
            
            _getBalanceHandlerMock
                .Setup(h => h.HandleAsync(It.IsAny<GetBalanceQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);

            // Act
            controller.GetBalance(accountId, CancellationToken.None).GetAwaiter().GetResult();

            // Assert - Balance should use READ_BALANCE action
            return capturedAction == "READ_BALANCE";
        }
    }

    #endregion
}
