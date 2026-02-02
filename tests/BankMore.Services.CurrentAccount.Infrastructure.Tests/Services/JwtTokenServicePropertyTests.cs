using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
/// **Validates: Requirements 5.1, 5.2, 5.3**
/// 
/// Property 16: JWT Token Generation and Claims
/// *For any* valid CurrentAccount, generating a JWT token should produce a token that:
/// (a) is valid for 60 minutes (access token),
/// (b) contains claims for account ID (sub), account number, and holder name, and
/// (c) can be successfully validated by the token service.
/// </summary>
public class JwtTokenServicePropertyTests
{
    private readonly JwtSettings _settings;
    private readonly JwtTokenService _service;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public JwtTokenServicePropertyTests()
    {
        _settings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForPropertyTestingPurposes123!",
            Issuer = "BankMore.PropertyTest",
            Audience = "BankMore.PropertyTest.Audience",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        _service = new JwtTokenService(_settings);
        _tokenHandler = new JwtSecurityTokenHandler();
    }

    #region Helper Methods

    /// <summary>
    /// Creates a valid CurrentAccount with the given name.
    /// Uses a valid CPF for document creation.
    /// </summary>
    private static CurrentAccountAggregate CreateAccountWithName(string name)
    {
        // Use a valid CPF: 12345678909
        var document = Document.Create("12345678909");
        return CurrentAccountAggregate.Create(name, document, "hashedPassword123");
    }

    /// <summary>
    /// Generates a valid name from a seed byte.
    /// Ensures the name is non-empty and contains valid characters.
    /// </summary>
    private static string GenerateValidName(byte seed)
    {
        var names = new[]
        {
            "John Doe",
            "Maria Silva",
            "José Santos",
            "Ana Paula",
            "Carlos Eduardo",
            "Fernanda Lima",
            "Pedro Henrique",
            "Juliana Costa",
            "Lucas Oliveira",
            "Beatriz Souza"
        };
        return names[seed % names.Length];
    }

    /// <summary>
    /// Generates a name with specific length from seed bytes.
    /// </summary>
    private static string GenerateNameWithLength(byte seed, int length)
    {
        if (length <= 0) length = 1;
        var chars = new char[length];
        for (int i = 0; i < length; i++)
        {
            // Generate letters (A-Z, a-z)
            var charCode = (seed + i) % 52;
            chars[i] = charCode < 26 ? (char)('A' + charCode) : (char)('a' + (charCode - 26));
        }
        return new string(chars);
    }

    #endregion

    #region Property Tests - Token Generation

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, GenerateToken should return a non-null TokenResponse
    /// with non-empty access token, refresh token, and correct token type.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_WithValidAccount_ShouldReturnValidTokenResponse(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);

        return result != null &&
               !string.IsNullOrEmpty(result.AccessToken) &&
               !string.IsNullOrEmpty(result.RefreshToken) &&
               result.TokenType == "Bearer" &&
               result.ExpiresIn == 60 * 60; // 60 minutes in seconds
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, the generated access token should be a valid JWT
    /// that can be read by a JWT handler.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_AccessToken_ShouldBeValidJwt(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);

        return _tokenHandler.CanReadToken(result.AccessToken);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, the generated refresh token should be a valid Base64 string.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_RefreshToken_ShouldBeValidBase64(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);

        try
        {
            Convert.FromBase64String(result.RefreshToken);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    #endregion

    #region Property Tests - Claims Verification (Requirement 5.3)

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For any valid account, the generated JWT should contain the account ID as the 'sub' claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldContainAccountIdClaim(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var subClaim = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
        return subClaim != null && subClaim.Value == account.AccountId.ToString();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For any valid account, the generated JWT should contain the account number claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldContainAccountNumberClaim(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var accountNumberClaim = token.Claims.FirstOrDefault(c => c.Type == JwtTokenService.AccountNumberClaimType);
        return accountNumberClaim != null && accountNumberClaim.Value == account.AccountNumber.Value;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For any valid account, the generated JWT should contain the holder name claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldContainHolderNameClaim(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var nameClaim = token.Claims.FirstOrDefault(c => c.Type == JwtTokenService.NameClaimType);
        return nameClaim != null && nameClaim.Value == account.Name;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For any valid account, the generated JWT should contain all three required claims:
    /// account ID (sub), account number, and holder name.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldContainAllRequiredClaims(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var hasSubClaim = token.Claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == account.AccountId.ToString());
        var hasAccountNumberClaim = token.Claims.Any(c => c.Type == JwtTokenService.AccountNumberClaimType && c.Value == account.AccountNumber.Value);
        var hasNameClaim = token.Claims.Any(c => c.Type == JwtTokenService.NameClaimType && c.Value == account.Name);

        return hasSubClaim && hasAccountNumberClaim && hasNameClaim;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For any valid account with names of various lengths, the name claim should be preserved exactly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool GenerateToken_WithVariousNameLengths_ShouldPreserveNameExactly(byte seed, PositiveInt lengthFactor)
    {
        // Generate names of different lengths (1-50 characters)
        var length = (lengthFactor.Get % 50) + 1;
        var name = GenerateNameWithLength(seed, length);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var nameClaim = token.Claims.FirstOrDefault(c => c.Type == JwtTokenService.NameClaimType);
        return nameClaim != null && nameClaim.Value == name;
    }

    #endregion

    #region Property Tests - Token Expiration (Requirement 5.1)

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1**
    /// 
    /// For any valid account, the access token should expire in approximately 60 minutes.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_AccessToken_ShouldExpireIn60Minutes(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);
        var beforeGeneration = DateTime.UtcNow;

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var expectedExpiration = beforeGeneration.AddMinutes(60);
        var tolerance = TimeSpan.FromSeconds(10);

        return Math.Abs((token.ValidTo - expectedExpiration).TotalSeconds) <= tolerance.TotalSeconds;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1**
    /// 
    /// For any valid account, the ExpiresIn field should be exactly 3600 seconds (60 minutes).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ExpiresIn_ShouldBe3600Seconds(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);

        return result.ExpiresIn == 3600; // 60 minutes * 60 seconds
    }

    #endregion

    #region Property Tests - Token Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, the generated access token should be successfully validated
    /// by the same token service.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldBeValidatableByService(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        return principal != null && principal.Identity != null && principal.Identity.IsAuthenticated;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, validating the generated token should return a ClaimsPrincipal
    /// with the correct account ID claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidateToken_ShouldReturnCorrectAccountId(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        if (principal == null) return false;

        var subClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
        return subClaim != null && subClaim.Value == account.AccountId.ToString();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, validating the generated token should return a ClaimsPrincipal
    /// with the correct account number claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidateToken_ShouldReturnCorrectAccountNumber(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        if (principal == null) return false;

        var accountNumberClaim = principal.FindFirst(JwtTokenService.AccountNumberClaimType);
        return accountNumberClaim != null && accountNumberClaim.Value == account.AccountNumber.Value;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, validating the generated token should return a ClaimsPrincipal
    /// with the correct holder name claim.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidateToken_ShouldReturnCorrectHolderName(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        if (principal == null) return false;

        var nameClaim = principal.FindFirst(JwtTokenService.NameClaimType);
        return nameClaim != null && nameClaim.Value == account.Name;
    }

    #endregion

    #region Property Tests - Token Uniqueness

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, generating tokens multiple times should produce different tokens
    /// (due to different JTI claims and timestamps).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool GenerateToken_CalledMultipleTimes_ShouldProduceDifferentTokens(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result1 = _service.GenerateToken(account);
        var result2 = _service.GenerateToken(account);

        return result1.AccessToken != result2.AccessToken &&
               result1.RefreshToken != result2.RefreshToken;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, each generated token should have a unique JTI (JWT ID) claim.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool GenerateToken_ShouldHaveUniqueJtiClaim(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result1 = _service.GenerateToken(account);
        var result2 = _service.GenerateToken(account);

        var token1 = _tokenHandler.ReadJwtToken(result1.AccessToken);
        var token2 = _tokenHandler.ReadJwtToken(result2.AccessToken);

        var jti1 = token1.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
        var jti2 = token2.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;

        return jti1 != null && jti2 != null && jti1 != jti2;
    }

    #endregion

    #region Property Tests - Refresh Token (Requirement 5.2)

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.2**
    /// 
    /// For any valid account, the refresh token should be usable to obtain new tokens.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool RefreshToken_ShouldReturnNewValidTokens(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var originalTokens = _service.GenerateToken(account);
        var refreshedTokens = _service.RefreshToken(originalTokens.RefreshToken);

        return refreshedTokens != null &&
               !string.IsNullOrEmpty(refreshedTokens.AccessToken) &&
               !string.IsNullOrEmpty(refreshedTokens.RefreshToken) &&
               refreshedTokens.TokenType == "Bearer";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.2, 5.3**
    /// 
    /// For any valid account, refreshing the token should preserve the account claims.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool RefreshToken_ShouldPreserveAccountClaims(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var originalTokens = _service.GenerateToken(account);
        var refreshedTokens = _service.RefreshToken(originalTokens.RefreshToken);

        if (refreshedTokens == null) return false;

        var token = _tokenHandler.ReadJwtToken(refreshedTokens.AccessToken);

        var hasCorrectSub = token.Claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == account.AccountId.ToString());
        var hasCorrectAccountNumber = token.Claims.Any(c => c.Type == JwtTokenService.AccountNumberClaimType && c.Value == account.AccountNumber.Value);
        var hasCorrectName = token.Claims.Any(c => c.Type == JwtTokenService.NameClaimType && c.Value == account.Name);

        return hasCorrectSub && hasCorrectAccountNumber && hasCorrectName;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.2**
    /// 
    /// For any valid account, refresh tokens should be single-use (using the same refresh token twice should fail).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool RefreshToken_ShouldBeSingleUse(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var originalTokens = _service.GenerateToken(account);
        var firstRefresh = _service.RefreshToken(originalTokens.RefreshToken);
        var secondRefresh = _service.RefreshToken(originalTokens.RefreshToken);

        return firstRefresh != null && secondRefresh == null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.2**
    /// 
    /// For any valid account, chained refresh operations should work correctly.
    /// </summary>
    [Property(MaxTest = 30)]
    public bool RefreshToken_ChainedRefresh_ShouldWork(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var originalTokens = _service.GenerateToken(account);
        var firstRefresh = _service.RefreshToken(originalTokens.RefreshToken);

        if (firstRefresh == null) return false;

        var secondRefresh = _service.RefreshToken(firstRefresh.RefreshToken);

        return secondRefresh != null &&
               !string.IsNullOrEmpty(secondRefresh.AccessToken) &&
               secondRefresh.AccessToken != firstRefresh.AccessToken;
    }

    #endregion

    #region Property Tests - Token Issuer and Audience

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, the generated token should have the correct issuer.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldHaveCorrectIssuer(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        return token.Issuer == _settings.Issuer;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, the generated token should have the correct audience.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GenerateToken_ShouldHaveCorrectAudience(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        return token.Audiences.Contains(_settings.Audience);
    }

    #endregion

    #region Property Tests - Token Security

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, a token generated with a different secret should not validate.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidateToken_WithDifferentSecret_ShouldFail(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var differentSettings = new JwtSettings
        {
            Secret = "DifferentSecretKeyThatIsAtLeast32CharactersLong!",
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);

        var result = differentService.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        return principal == null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, a token generated with a different issuer should not validate.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidateToken_WithDifferentIssuer_ShouldFail(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var differentSettings = new JwtSettings
        {
            Secret = _settings.Secret,
            Issuer = "DifferentIssuer",
            Audience = _settings.Audience,
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);

        var result = differentService.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        return principal == null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.1, 5.2, 5.3**
    /// 
    /// For any valid account, a token generated with a different audience should not validate.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidateToken_WithDifferentAudience_ShouldFail(byte nameSeed)
    {
        var name = GenerateValidName(nameSeed);
        var account = CreateAccountWithName(name);

        var differentSettings = new JwtSettings
        {
            Secret = _settings.Secret,
            Issuer = _settings.Issuer,
            Audience = "DifferentAudience",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);

        var result = differentService.GenerateToken(account);
        var principal = _service.ValidateToken(result.AccessToken);

        return principal == null;
    }

    #endregion

    #region Property Tests - Names with Special Characters

    /// <summary>
    /// Feature: bankmore-foundation, Property 16: JWT Token Generation and Claims
    /// **Validates: Requirements 5.3**
    /// 
    /// For accounts with names containing special characters, the name claim should be preserved exactly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool GenerateToken_WithSpecialCharacterNames_ShouldPreserveName(byte index)
    {
        var specialNames = new[]
        {
            "José da Silva",
            "María García",
            "François Müller",
            "Björk Guðmundsdóttir",
            "Владимир Путин",
            "田中太郎",
            "محمد علي",
            "O'Brien",
            "Jean-Pierre",
            "Anna-Maria"
        };

        var name = specialNames[index % specialNames.Length];
        var account = CreateAccountWithName(name);

        var result = _service.GenerateToken(account);
        var token = _tokenHandler.ReadJwtToken(result.AccessToken);

        var nameClaim = token.Claims.FirstOrDefault(c => c.Type == JwtTokenService.NameClaimType);
        return nameClaim != null && nameClaim.Value == name;
    }

    #endregion
}
