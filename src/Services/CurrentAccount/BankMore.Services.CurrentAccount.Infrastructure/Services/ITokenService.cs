using System.Security.Claims;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Interface for JWT token generation and validation operations.
/// Implementations should generate access tokens with account claims
/// and refresh tokens for token renewal.
/// </summary>
/// <remarks>
/// Requirements: 5.1 - Generate JWT access token valid for 60 minutes
/// Requirements: 5.2 - Generate refresh token valid for 3 days
/// Requirements: 5.3 - JWT token contains claims for account ID, account number, and holder name
/// </remarks>
public interface ITokenService
{
    /// <summary>
    /// Generates access and refresh tokens for the specified account.
    /// </summary>
    /// <param name="account">The current account to generate tokens for.</param>
    /// <returns>A TokenResponse containing access token, refresh token, and expiration information.</returns>
    TokenResponse GenerateToken(CurrentAccountAggregate account);

    /// <summary>
    /// Validates a JWT access token and returns the claims principal.
    /// </summary>
    /// <param name="token">The JWT access token to validate.</param>
    /// <returns>The ClaimsPrincipal if the token is valid; null if invalid or expired.</returns>
    ClaimsPrincipal? ValidateToken(string token);

    /// <summary>
    /// Refreshes an access token using a valid refresh token.
    /// </summary>
    /// <param name="refreshToken">The refresh token to use for renewal.</param>
    /// <returns>A new TokenResponse if the refresh token is valid; null if invalid or expired.</returns>
    TokenResponse? RefreshToken(string refreshToken);
}

/// <summary>
/// Represents the response containing JWT tokens and metadata.
/// </summary>
public class TokenResponse
{
    /// <summary>
    /// Gets or sets the JWT access token.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the refresh token for obtaining new access tokens.
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of seconds until the access token expires.
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Gets or sets the token type (always "Bearer").
    /// </summary>
    public string TokenType { get; set; } = "Bearer";
}
