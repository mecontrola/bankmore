using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// HTTP client implementation for communicating with the Current Account API.
/// Handles account validation and transaction execution.
/// </summary>
/// <remarks>
/// Requirements: 2.5 - Validate accounts by calling the Current_Account_API
/// Requirements: 5.1 - Debit the source account via Current_Account_API
/// Requirements: 5.2 - Credit the destination account via Current_Account_API
/// </remarks>
public class CurrentAccountClient : ICurrentAccountClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CurrentAccountClient> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="CurrentAccountClient"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client configured with base URL and resilience policies.</param>
    /// <param name="logger">The logger instance.</param>
    public CurrentAccountClient(HttpClient httpClient, ILogger<CurrentAccountClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<AccountInfo?> GetAccountByIdAsync(Guid accountId, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Getting account by ID: {AccountId}", accountId);

            var response = await _httpClient.GetAsync($"api/v1/accounts/{accountId}/balance", ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Account not found: {AccountId}", accountId);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceApiResponse>(JsonOptions, ct);

            if (balanceResponse is null)
            {
                _logger.LogWarning("Failed to deserialize balance response for account: {AccountId}", accountId);
                return null;
            }

            return new AccountInfo(
                AccountId: balanceResponse.AccountId,
                AccountNumber: balanceResponse.AccountNumber,
                Name: balanceResponse.Name,
                IsActive: true); // If we can get balance, account is active
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Account not found: {AccountId}", accountId);
            return null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            // Account might be inactive
            _logger.LogWarning("Account may be inactive: {AccountId}", accountId);
            return await TryGetInactiveAccountAsync(accountId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting account by ID: {AccountId}", accountId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<AccountInfo?> GetAccountByNumberAsync(string accountNumber, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Getting account by number: {AccountNumber}", accountNumber);

            // The Current Account API doesn't have a direct endpoint to get account by number
            // We need to use a search or lookup endpoint if available
            // For now, we'll use a query parameter approach
            var response = await _httpClient.GetAsync($"api/v1/accounts/by-number/{accountNumber}", ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Account not found by number: {AccountNumber}", accountNumber);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var accountResponse = await response.Content.ReadFromJsonAsync<AccountLookupResponse>(JsonOptions, ct);

            if (accountResponse is null)
            {
                _logger.LogWarning("Failed to deserialize account response for number: {AccountNumber}", accountNumber);
                return null;
            }

            return new AccountInfo(
                AccountId: accountResponse.AccountId,
                AccountNumber: accountResponse.AccountNumber,
                Name: accountResponse.Name,
                IsActive: accountResponse.IsActive);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Account not found by number: {AccountNumber}", accountNumber);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting account by number: {AccountNumber}", accountNumber);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<decimal> GetBalanceAsync(Guid accountId, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Getting balance for account: {AccountId}", accountId);

            var response = await _httpClient.GetAsync($"api/v1/accounts/{accountId}/balance", ct);
            response.EnsureSuccessStatusCode();

            var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceApiResponse>(JsonOptions, ct);

            if (balanceResponse is null)
            {
                throw new InvalidOperationException($"Failed to get balance for account: {accountId}");
            }

            _logger.LogDebug("Balance for account {AccountId}: {Balance}", accountId, balanceResponse.Balance);
            return balanceResponse.Balance;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting balance for account: {AccountId}", accountId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DebitAccountAsync(Guid accountId, decimal amount, string requestId, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Debiting account {AccountId} with amount {Amount}, RequestId: {RequestId}",
                accountId, amount, requestId);

            var request = new TransactionRequest
            {
                Type = "Debit",
                Amount = amount,
                Description = $"Transfer debit - RequestId: {requestId}"
            };

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/v1/accounts/{accountId}/transactions")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            httpRequest.Headers.Add("X-Idempotency-Key", $"debit-{requestId}");

            var response = await _httpClient.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Successfully debited account {AccountId} with amount {Amount}",
                    accountId, amount);
                return true;
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errorContent = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Failed to debit account {AccountId}: {Error}",
                    accountId, errorContent);
                return false;
            }

            response.EnsureSuccessStatusCode();
            return false;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            _logger.LogWarning(
                "Failed to debit account {AccountId} - insufficient funds or invalid request",
                accountId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error debiting account {AccountId}", accountId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> CreditAccountAsync(string accountNumber, decimal amount, string requestId, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Crediting account {AccountNumber} with amount {Amount}, RequestId: {RequestId}",
                accountNumber, amount, requestId);

            // First, we need to get the account ID from the account number
            var accountInfo = await GetAccountByNumberAsync(accountNumber, ct);

            if (accountInfo is null)
            {
                _logger.LogWarning("Cannot credit - account not found: {AccountNumber}", accountNumber);
                return false;
            }

            var request = new TransactionRequest
            {
                Type = "Credit",
                Amount = amount,
                Description = $"Transfer credit - RequestId: {requestId}"
            };

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/v1/accounts/{accountInfo.AccountId}/transactions")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            httpRequest.Headers.Add("X-Idempotency-Key", $"credit-{requestId}");

            var response = await _httpClient.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Successfully credited account {AccountNumber} with amount {Amount}",
                    accountNumber, amount);
                return true;
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var errorContent = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Failed to credit account {AccountNumber}: {Error}",
                    accountNumber, errorContent);
                return false;
            }

            response.EnsureSuccessStatusCode();
            return false;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            _logger.LogWarning(
                "Failed to credit account {AccountNumber} - invalid request",
                accountNumber);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error crediting account {AccountNumber}", accountNumber);
            throw;
        }
    }

    /// <summary>
    /// Attempts to get account information for an inactive account.
    /// </summary>
    private async Task<AccountInfo?> TryGetInactiveAccountAsync(Guid accountId, CancellationToken ct)
    {
        try
        {
            // Try to get account info from a different endpoint that might return inactive accounts
            var response = await _httpClient.GetAsync($"api/v1/accounts/{accountId}", ct);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var accountResponse = await response.Content.ReadFromJsonAsync<AccountLookupResponse>(JsonOptions, ct);

            if (accountResponse is null)
            {
                return null;
            }

            return new AccountInfo(
                AccountId: accountResponse.AccountId,
                AccountNumber: accountResponse.AccountNumber,
                Name: accountResponse.Name,
                IsActive: accountResponse.IsActive);
        }
        catch
        {
            return null;
        }
    }

    #region Internal DTOs for API Communication

    /// <summary>
    /// Response DTO for balance API endpoint.
    /// </summary>
    private sealed class BalanceApiResponse
    {
        [JsonPropertyName("accountId")]
        public Guid AccountId { get; set; }

        [JsonPropertyName("accountNumber")]
        public string AccountNumber { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("balance")]
        public decimal Balance { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "BRL";
    }

    /// <summary>
    /// Response DTO for account lookup endpoint.
    /// </summary>
    private sealed class AccountLookupResponse
    {
        [JsonPropertyName("accountId")]
        public Guid AccountId { get; set; }

        [JsonPropertyName("accountNumber")]
        public string AccountNumber { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Request DTO for transaction execution.
    /// </summary>
    private sealed class TransactionRequest
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    #endregion
}
