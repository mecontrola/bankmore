namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Result returned after successful authentication.
/// Contains JWT tokens and account information.
/// </summary>
/// <param name="AccessToken">The JWT access token for API authentication.</param>
/// <param name="RefreshToken">The refresh token for obtaining new access tokens.</param>
/// <param name="ExpiresIn">The number of seconds until the access token expires.</param>
/// <param name="AccountId">The unique identifier (GUID) of the authenticated account.</param>
/// <remarks>
/// Requirements: 5.1 - Access token valid for 60 minutes (3600 seconds)
/// Requirements: 5.2 - Refresh token valid for 3 days
/// Requirements: 5.3 - JWT contains claims for account ID, account number, and holder name
/// </remarks>
public record LoginResult(string AccessToken, string RefreshToken, int ExpiresIn, Guid AccountId);
