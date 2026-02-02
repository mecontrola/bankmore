using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// JWT token service implementation using HMAC-SHA256 for signing.
/// Generates access tokens (60 minutes) and refresh tokens (3 days).
/// </summary>
/// <remarks>
/// Requirements: 5.1 - Generate JWT access token valid for 60 minutes
/// Requirements: 5.2 - Generate refresh token valid for 3 days
/// Requirements: 5.3 - JWT token contains claims for account ID, account number, and holder name
/// </remarks>
public class JwtTokenService : ITokenService
{
    private readonly JwtSettings _settings;
    private readonly Dictionary<string, RefreshTokenData> _refreshTokenStore;
    private readonly object _lockObject = new();

    /// <summary>
    /// Custom claim type for account number.
    /// </summary>
    public const string AccountNumberClaimType = "account_number";

    /// <summary>
    /// Custom claim type for holder name.
    /// </summary>
    public const string NameClaimType = "name";

    /// <summary>
    /// Initializes a new instance of the JwtTokenService with the specified settings.
    /// </summary>
    /// <param name="settings">The JWT configuration settings.</param>
    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings?.Value);
        _settings = settings.Value;
        ValidateSettings(_settings);
        _refreshTokenStore = new Dictionary<string, RefreshTokenData>();
    }

    /// <summary>
    /// Initializes a new instance of the JwtTokenService with direct settings (for testing).
    /// </summary>
    /// <param name="settings">The JWT configuration settings.</param>
    public JwtTokenService(JwtSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ValidateSettings(settings);
        _settings = settings;
        _refreshTokenStore = new Dictionary<string, RefreshTokenData>();
    }

    private static void ValidateSettings(JwtSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Secret))
            throw new ArgumentException("JWT secret cannot be null or empty.", nameof(settings));

        if (settings.Secret.Length < 32)
            throw new ArgumentException("JWT secret must be at least 32 characters for security.", nameof(settings));

        if (string.IsNullOrWhiteSpace(settings.Issuer))
            throw new ArgumentException("JWT issuer cannot be null or empty.", nameof(settings));

        if (string.IsNullOrWhiteSpace(settings.Audience))
            throw new ArgumentException("JWT audience cannot be null or empty.", nameof(settings));

        if (settings.AccessTokenExpirationMinutes <= 0)
            throw new ArgumentException("Access token expiration must be positive.", nameof(settings));

        if (settings.RefreshTokenExpirationDays <= 0)
            throw new ArgumentException("Refresh token expiration must be positive.", nameof(settings));
    }

    /// <inheritdoc />
    public TokenResponse GenerateToken(CurrentAccountAggregate account)
    {
        ArgumentNullException.ThrowIfNull(account);

        var accessToken = GenerateAccessToken(account);
        var refreshToken = GenerateRefreshToken(account);

        return new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _settings.AccessTokenExpirationMinutes * 60,
            TokenType = "Bearer"
        };
    }

    /// <inheritdoc />
    public ClaimsPrincipal? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_settings.Secret);

        try
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _settings.Issuer,
                ValidateAudience = true,
                ValidAudience = _settings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            // Verify the token uses the expected algorithm
            if (validatedToken is JwtSecurityToken jwtToken &&
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                return null;
            }

            return principal;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public TokenResponse? RefreshToken(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        RefreshTokenData? tokenData;
        lock (_lockObject)
        {
            if (!_refreshTokenStore.TryGetValue(refreshToken, out tokenData))
                return null;

            // Check if refresh token has expired
            if (tokenData.ExpiresAt <= DateTime.UtcNow)
            {
                _refreshTokenStore.Remove(refreshToken);
                return null;
            }

            // Remove the old refresh token (single use)
            _refreshTokenStore.Remove(refreshToken);
        }

        // Generate new tokens
        var newAccessToken = GenerateAccessTokenFromData(tokenData);
        var newRefreshToken = GenerateRefreshTokenFromData(tokenData);

        return new TokenResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = _settings.AccessTokenExpirationMinutes * 60,
            TokenType = "Bearer"
        };
    }

    private string GenerateAccessToken(CurrentAccountAggregate account)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_settings.Secret);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.AccountId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(AccountNumberClaimType, account.AccountNumber.Value),
            new(NameClaimType, account.Name)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private string GenerateAccessTokenFromData(RefreshTokenData data)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_settings.Secret);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, data.AccountId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(AccountNumberClaimType, data.AccountNumber),
            new(NameClaimType, data.Name)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private string GenerateRefreshToken(CurrentAccountAggregate account)
    {
        var refreshToken = GenerateSecureToken();
        var expiresAt = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpirationDays);

        var tokenData = new RefreshTokenData
        {
            AccountId = account.AccountId,
            AccountNumber = account.AccountNumber.Value,
            Name = account.Name,
            ExpiresAt = expiresAt
        };

        lock (_lockObject)
        {
            _refreshTokenStore[refreshToken] = tokenData;
        }

        return refreshToken;
    }

    private string GenerateRefreshTokenFromData(RefreshTokenData data)
    {
        var refreshToken = GenerateSecureToken();
        var expiresAt = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpirationDays);

        var newTokenData = new RefreshTokenData
        {
            AccountId = data.AccountId,
            AccountNumber = data.AccountNumber,
            Name = data.Name,
            ExpiresAt = expiresAt
        };

        lock (_lockObject)
        {
            _refreshTokenStore[refreshToken] = newTokenData;
        }

        return refreshToken;
    }

    private static string GenerateSecureToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    /// <summary>
    /// Internal data structure for storing refresh token information.
    /// </summary>
    private class RefreshTokenData
    {
        public Guid AccountId { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}

/// <summary>
/// Configuration settings for JWT token generation.
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// Gets or sets the secret key used for signing tokens.
    /// Must be at least 32 characters for security.
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token issuer (iss claim).
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token audience (aud claim).
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the access token expiration time in minutes.
    /// Default: 60 minutes (1 hour).
    /// </summary>
    public int AccessTokenExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Gets or sets the refresh token expiration time in days.
    /// Default: 3 days (72 hours).
    /// </summary>
    public int RefreshTokenExpirationDays { get; set; } = 3;
}
