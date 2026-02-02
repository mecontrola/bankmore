using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// HTTP client for Current Account API operations.
/// </summary>
public class CurrentAccountClient : ICurrentAccountClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CurrentAccountClient> _logger;

    public CurrentAccountClient(HttpClient httpClient, ILogger<CurrentAccountClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> DebitAccountAsync(Guid accountId, decimal amount, string requestId, CancellationToken ct = default)
    {
        try
        {
            var request = new
            {
                RequestId = requestId,
                Type = "D",
                Amount = amount,
                Description = "Transfer fee"
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"/api/v1/accounts/{accountId}/transactions",
                request,
                ct);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully debited {Amount} from account {AccountId}", amount, accountId);
                return true;
            }

            _logger.LogWarning("Failed to debit account {AccountId}. Status: {StatusCode}", accountId, response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error debiting account {AccountId}", accountId);
            return false;
        }
    }
}
