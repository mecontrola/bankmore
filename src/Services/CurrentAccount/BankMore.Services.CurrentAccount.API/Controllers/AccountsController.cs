using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.API.Application.Queries;
using BankMore.Services.CurrentAccount.API.Controllers.DTOs;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.HAL;
using BankMore.Shared.Application.Responses;
using BankMore.Shared.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Services.CurrentAccount.API.Controllers;

/// <summary>
/// Controller for managing current accounts, authentication, and transactions.
/// Implements HATEOAS with HAL-formatted responses.
/// </summary>
/// <remarks>
/// Requirements: 8.1 - Account creation response includes HAL links
/// Requirements: 8.2 - Balance query response includes HAL links
/// Requirements: 8.3 - Login response includes HAL links
/// Requirements: 8.4 - Transaction list includes pagination links and embedded resources
/// Requirements: 12.2 - LGPD data export endpoint
/// Requirements: 12.4 - LGPD right to erasure endpoint
/// Requirements: 12.6 - Log all personal data access for compliance auditing
/// </remarks>
[ApiController]
[Route("api/v1/accounts")]
[Produces("application/json")]
public class AccountsController : ControllerBase
{
    private readonly ICommandHandler<CreateAccountCommand, CreateAccountResult> _createAccountHandler;
    private readonly ICommandHandler<LoginCommand, LoginResult> _loginHandler;
    private readonly ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult> _executeTransactionHandler;
    private readonly IQueryHandler<GetBalanceQuery, GetBalanceResult> _getBalanceHandler;
    private readonly IQueryHandler<GetTransactionsQuery, GetTransactionsResult> _getTransactionsHandler;
    private readonly ICurrentAccountRepository _accountRepository;
    private readonly IDataExportService _dataExportService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AccountsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountsController"/> class.
    /// </summary>
    public AccountsController(
        ICommandHandler<CreateAccountCommand, CreateAccountResult> createAccountHandler,
        ICommandHandler<LoginCommand, LoginResult> loginHandler,
        ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult> executeTransactionHandler,
        IQueryHandler<GetBalanceQuery, GetBalanceResult> getBalanceHandler,
        IQueryHandler<GetTransactionsQuery, GetTransactionsResult> getTransactionsHandler,
        ICurrentAccountRepository accountRepository,
        IDataExportService dataExportService,
        IAuditService auditService,
        ILogger<AccountsController> logger)
    {
        _createAccountHandler = createAccountHandler ?? throw new ArgumentNullException(nameof(createAccountHandler));
        _loginHandler = loginHandler ?? throw new ArgumentNullException(nameof(loginHandler));
        _executeTransactionHandler = executeTransactionHandler ?? throw new ArgumentNullException(nameof(executeTransactionHandler));
        _getBalanceHandler = getBalanceHandler ?? throw new ArgumentNullException(nameof(getBalanceHandler));
        _getTransactionsHandler = getTransactionsHandler ?? throw new ArgumentNullException(nameof(getTransactionsHandler));
        _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
        _dataExportService = dataExportService ?? throw new ArgumentNullException(nameof(dataExportService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates a new current account.
    /// </summary>
    /// <param name="request">The account creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created account with HAL links.</returns>
    /// <response code="201">Account created successfully.</response>
    /// <response code="400">Invalid request data or duplicate document.</response>
    [HttpPost]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var command = new CreateAccountCommand(
            Document: request.Document,
            Name: request.Name,
            Password: request.Password,
            IpAddress: ipAddress);

        var result = await _createAccountHandler.HandleAsync(command, cancellationToken);

        var response = new AccountResponse
        {
            AccountId = result.AccountId,
            AccountNumber = result.AccountNumber,
            Links = CreateAccountLinks(result.AccountId)
        };

        var locationUri = Url.Action(nameof(GetBalance), new { id = result.AccountId });
        return Created(locationUri ?? $"/api/v1/accounts/{result.AccountId}/balance", response);
    }

    /// <summary>
    /// Authenticates a user and returns JWT tokens.
    /// </summary>
    /// <param name="request">The login credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JWT tokens with HAL links.</returns>
    /// <response code="200">Authentication successful.</response>
    /// <response code="401">Invalid credentials.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var command = new LoginCommand(
            Document: request.Document,
            Password: request.Password);

        var result = await _loginHandler.HandleAsync(command, cancellationToken);

        var response = new LoginResponse
        {
            AccessToken = result.AccessToken,
            RefreshToken = result.RefreshToken,
            ExpiresIn = result.ExpiresIn,
            TokenType = "Bearer",
            AccountId = result.AccountId,
            Links = CreateLoginLinks(result.AccountId)
        };

        return Ok(response);
    }

    /// <summary>
    /// Gets the balance for a specific account.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The account balance with HAL links.</returns>
    /// <response code="200">Balance retrieved successfully.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    /// <remarks>
    /// Requirements: 12.6 - Log all personal data access for compliance auditing
    /// </remarks>
    [HttpGet("{id:guid}/balance")]
    [Authorize]
    [ProducesResponseType(typeof(BalanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBalance(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetBalanceQuery(id);
        var result = await _getBalanceHandler.HandleAsync(query, cancellationToken);

        // Log personal data access for LGPD compliance (Requirement 12.6)
        await LogPersonalDataAccessAsync(id, "READ_BALANCE", cancellationToken);

        var response = new BalanceResponse
        {
            AccountId = result.AccountId,
            AccountNumber = result.AccountNumber,
            Name = result.Name,
            Balance = result.Balance,
            Currency = result.Currency,
            Links = CreateBalanceLinks(id)
        };

        return Ok(response);
    }

    /// <summary>
    /// Executes a transaction (credit or debit) on an account.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="request">The transaction details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The transaction result with HAL links.</returns>
    /// <response code="201">Transaction executed successfully.</response>
    /// <response code="400">Invalid request or insufficient funds.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    [HttpPost("{id:guid}/transactions")]
    [Authorize]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExecuteTransaction(
        [FromRoute] Guid id,
        [FromBody] ExecuteTransactionRequest request,
        CancellationToken cancellationToken)
    {
        // Get idempotency key from header for request ID
        var requestId = HttpContext.Request.Headers["X-Idempotency-Key"].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        var command = new ExecuteTransactionCommand(
            AccountId: id,
            Type: request.Type,
            Amount: request.Amount,
            Description: request.Description,
            RequestId: requestId);

        var result = await _executeTransactionHandler.HandleAsync(command, cancellationToken);

        var response = new TransactionResponse
        {
            TransactionId = result.TransactionId,
            NewBalance = result.NewBalance,
            Currency = "BRL",
            TransactionDate = result.TransactionDate,
            Links = CreateTransactionLinks(id, result.TransactionId)
        };

        var locationUri = Url.Action(nameof(GetTransactions), new { id });
        return Created(locationUri ?? $"/api/v1/accounts/{id}/transactions", response);
    }

    /// <summary>
    /// Gets paginated transaction history for an account.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="page">The page number (default: 1).</param>
    /// <param name="pageSize">The page size (default: 20, max: 100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paginated transactions with HAL links.</returns>
    /// <response code="200">Transactions retrieved successfully.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    [HttpGet("{id:guid}/transactions")]
    [Authorize]
    [ProducesResponseType(typeof(TransactionsListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(
        [FromRoute] Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        // Validate and constrain pagination parameters
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = new GetTransactionsQuery(id, page, pageSize);
        var result = await _getTransactionsHandler.HandleAsync(query, cancellationToken);

        var response = new TransactionsListResponse
        {
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            Links = CreateTransactionListLinks(id, result.Page, result.PageSize, result.TotalPages),
            Embedded = new TransactionsEmbedded
            {
                Transactions = result.Items.Select(t => new TransactionItemResponse
                {
                    Id = t.Id,
                    Type = t.Type,
                    Amount = t.Amount,
                    Currency = t.Currency,
                    TransactionDate = t.TransactionDate,
                    Description = t.Description,
                    Links = new Dictionary<string, HalLink>
                    {
                        ["self"] = new HalLink { Href = $"/api/v1/accounts/{id}/transactions/{t.Id}", Method = "GET" }
                    }
                }).ToList()
            }
        };

        return Ok(response);
    }

    /// <summary>
    /// Deactivates an account.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>No content on success.</returns>
    /// <response code="204">Account deactivated successfully.</response>
    /// <response code="400">Account is already inactive.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    [HttpPatch("{id:guid}/deactivate")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateAccount(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var account = await _accountRepository.GetByIdAsync(id, cancellationToken);

        if (account is null)
        {
            throw new DomainException("Account not found", "INVALID_ACCOUNT");
        }

        account.Deactivate();
        await _accountRepository.UpdateAsync(account, cancellationToken);

        _logger.LogInformation("Account {AccountId} deactivated", id);

        return NoContent();
    }

    /// <summary>
    /// Exports all account data for LGPD data portability compliance.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>All account data in JSON format with sensitive fields masked.</returns>
    /// <response code="200">Data exported successfully.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    /// <remarks>
    /// Requirements: 12.6 - Log all personal data access for compliance auditing
    /// </remarks>
    [HttpGet("{id:guid}/export-data")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportData(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var exportResult = await _dataExportService.ExportAccountDataAsync(id, cancellationToken);

        // Log personal data access for LGPD compliance (Requirement 12.6)
        await LogPersonalDataAccessAsync(id, "EXPORT_DATA", cancellationToken);

        _logger.LogInformation("Data export requested for account {AccountId}", id);

        return Ok(exportResult);
    }

    /// <summary>
    /// Deletes an account (LGPD right to erasure).
    /// Anonymizes personal data while preserving transaction records.
    /// </summary>
    /// <param name="id">The account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>No content on success.</returns>
    /// <response code="204">Account anonymized successfully.</response>
    /// <response code="401">Unauthorized access.</response>
    /// <response code="404">Account not found.</response>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAccount(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var account = await _accountRepository.GetByIdAsync(id, cancellationToken);

        if (account is null)
        {
            throw new DomainException("Account not found", "INVALID_ACCOUNT");
        }

        // Anonymize the account (LGPD right to erasure)
        account.Anonymize();
        await _accountRepository.UpdateAsync(account, cancellationToken);

        _logger.LogInformation("Account {AccountId} anonymized (LGPD right to erasure)", id);

        return NoContent();
    }

    #region HAL Link Helpers

    /// <summary>
    /// Creates HAL links for account creation response.
    /// </summary>
    private Dictionary<string, HalLink> CreateAccountLinks(Guid accountId)
    {
        return new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = $"/api/v1/accounts/{accountId}", Method = "GET" },
            ["balance"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/balance", Method = "GET", Title = "Get account balance" },
            ["transactions"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "GET", Title = "List transactions" },
            ["deposit"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "POST", Title = "Make a deposit" },
            ["deactivate"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/deactivate", Method = "PATCH", Title = "Deactivate account" },
            ["export-data"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/export-data", Method = "GET", Title = "Export account data (LGPD)" }
        };
    }

    /// <summary>
    /// Creates HAL links for login response.
    /// </summary>
    private Dictionary<string, HalLink> CreateLoginLinks(Guid accountId)
    {
        return new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = "/api/v1/accounts/login", Method = "POST" },
            ["account"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/balance", Method = "GET", Title = "Get account details" },
            ["refresh"] = new HalLink { Href = "/api/v1/accounts/refresh", Method = "POST", Title = "Refresh access token" }
        };
    }

    /// <summary>
    /// Creates HAL links for balance response.
    /// </summary>
    private Dictionary<string, HalLink> CreateBalanceLinks(Guid accountId)
    {
        return new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/balance", Method = "GET" },
            ["account"] = new HalLink { Href = $"/api/v1/accounts/{accountId}", Method = "GET", Title = "Get account" },
            ["transactions"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "GET", Title = "List transactions" },
            ["deposit"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "POST", Title = "Make a deposit" },
            ["withdraw"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "POST", Title = "Make a withdrawal" },
            ["transfer"] = new HalLink { Href = "/api/v1/transfers", Method = "POST", Title = "Transfer funds" }
        };
    }

    /// <summary>
    /// Creates HAL links for transaction response.
    /// </summary>
    private Dictionary<string, HalLink> CreateTransactionLinks(Guid accountId, int transactionId)
    {
        return new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions/{transactionId}", Method = "GET" },
            ["account"] = new HalLink { Href = $"/api/v1/accounts/{accountId}", Method = "GET", Title = "Get account" },
            ["balance"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/balance", Method = "GET", Title = "Get balance" },
            ["transactions"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions", Method = "GET", Title = "List transactions" }
        };
    }

    /// <summary>
    /// Creates HAL links for transaction list response with pagination.
    /// </summary>
    private Dictionary<string, HalLink> CreateTransactionListLinks(Guid accountId, int page, int pageSize, int totalPages)
    {
        var links = new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions?page={page}&pageSize={pageSize}", Method = "GET" },
            ["first"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions?page=1&pageSize={pageSize}", Method = "GET", Title = "First page" },
            ["last"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions?page={totalPages}&pageSize={pageSize}", Method = "GET", Title = "Last page" }
        };

        if (page > 1)
        {
            links["previous"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions?page={page - 1}&pageSize={pageSize}", Method = "GET", Title = "Previous page" };
        }

        if (page < totalPages)
        {
            links["next"] = new HalLink { Href = $"/api/v1/accounts/{accountId}/transactions?page={page + 1}&pageSize={pageSize}", Method = "GET", Title = "Next page" };
        }

        return links;
    }

    #endregion

    #region Personal Data Access Logging

    /// <summary>
    /// Logs personal data access for LGPD compliance auditing.
    /// </summary>
    /// <param name="accountId">The account ID being accessed.</param>
    /// <param name="action">The type of personal data access (e.g., READ_BALANCE, EXPORT_DATA).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <remarks>
    /// Requirements: 12.6 - THE System SHALL log all personal data access for compliance auditing
    /// </remarks>
    private async Task LogPersonalDataAccessAsync(Guid accountId, string action, CancellationToken cancellationToken)
    {
        try
        {
            // Extract user information from claims
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("account_id")?.Value;
            var userName = User.FindFirst("holder_name")?.Value ?? User.FindFirst("name")?.Value;

            // Get correlation ID from HttpContext
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            // Get IP address
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            // Get user agent
            var userAgent = HttpContext.Request.Headers.UserAgent.FirstOrDefault();

            await _auditService.CreateAndLogAsync(
                action: action,
                entityType: "CurrentAccount",
                entityId: accountId.ToString(),
                userId: userId,
                userName: userName,
                changes: null,
                ipAddress: ipAddress,
                userAgent: userAgent,
                correlationId: correlationId,
                cancellationToken: cancellationToken);

            _logger.LogDebug(
                "Personal data access logged: Action={Action}, AccountId={AccountId}, UserId={UserId}",
                action, accountId, userId);
        }
        catch (Exception ex)
        {
            // Log the error but don't fail the request
            _logger.LogError(ex, "Failed to log personal data access for account {AccountId}", accountId);
        }
    }

    #endregion
}
