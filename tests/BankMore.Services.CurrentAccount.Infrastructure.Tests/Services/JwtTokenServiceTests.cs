using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Options;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for JwtTokenService.
/// Tests verify JWT token generation, validation, and refresh functionality.
/// Requirements: 5.1, 5.2, 5.3
/// </summary>
public class JwtTokenServiceTests
{
    private readonly JwtSettings _validSettings;
    private readonly JwtTokenService _service;

    public JwtTokenServiceTests()
    {
        _validSettings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            Issuer = "BankMore.Test",
            Audience = "BankMore.Test.Audience",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        _service = new JwtTokenService(_validSettings);
    }

    private static CurrentAccountAggregate CreateValidAccount()
    {
        var document = Document.Create("12345678909");
        return CurrentAccountAggregate.Create("John Doe", document, "hashedPassword123");
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidSettings_ShouldCreateService()
    {
        // Act
        var service = new JwtTokenService(_validSettings);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithOptionsWrapper_ShouldCreateService()
    {
        // Arrange
        var options = Options.Create(_validSettings);

        // Act
        var service = new JwtTokenService(options);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullSettings_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new JwtTokenService((JwtSettings)null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullOptions_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new JwtTokenService((IOptions<JwtSettings>)null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithEmptySecret_ShouldThrowArgumentException()
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "",
            Issuer = "Test",
            Audience = "Test",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*secret*");
    }

    [Fact]
    public void Constructor_WithShortSecret_ShouldThrowArgumentException()
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "ShortSecret",
            Issuer = "Test",
            Audience = "Test",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*32 characters*");
    }

    [Fact]
    public void Constructor_WithEmptyIssuer_ShouldThrowArgumentException()
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            Issuer = "",
            Audience = "Test",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*issuer*");
    }

    [Fact]
    public void Constructor_WithEmptyAudience_ShouldThrowArgumentException()
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            Issuer = "Test",
            Audience = "",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*audience*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Constructor_WithInvalidAccessTokenExpiration_ShouldThrowArgumentException(int minutes)
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            Issuer = "Test",
            Audience = "Test",
            AccessTokenExpirationMinutes = minutes,
            RefreshTokenExpirationDays = 3
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*Access token expiration*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Constructor_WithInvalidRefreshTokenExpiration_ShouldThrowArgumentException(int days)
    {
        // Arrange
        var settings = new JwtSettings
        {
            Secret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            Issuer = "Test",
            Audience = "Test",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = days
        };

        // Act
        var action = () => new JwtTokenService(settings);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*Refresh token expiration*");
    }

    #endregion

    #region GenerateToken Tests

    [Fact]
    public void GenerateToken_WithValidAccount_ShouldReturnTokenResponse()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.TokenType.Should().Be("Bearer");
        result.ExpiresIn.Should().Be(60 * 60); // 60 minutes in seconds
    }

    [Fact]
    public void GenerateToken_WithNullAccount_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => _service.GenerateToken(null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void GenerateToken_AccessToken_ShouldBeValidJwt()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var canRead = handler.CanReadToken(result.AccessToken);
        canRead.Should().BeTrue();
    }

    [Fact]
    public void GenerateToken_AccessToken_ShouldContainRequiredClaims()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        token.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == account.AccountId.ToString());
        token.Claims.Should().Contain(c => c.Type == JwtTokenService.AccountNumberClaimType && c.Value == account.AccountNumber.Value);
        token.Claims.Should().Contain(c => c.Type == JwtTokenService.NameClaimType && c.Value == account.Name);
        token.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti);
        token.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Iat);
    }

    [Fact]
    public void GenerateToken_AccessToken_ShouldHaveCorrectIssuerAndAudience()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        token.Issuer.Should().Be(_validSettings.Issuer);
        token.Audiences.Should().Contain(_validSettings.Audience);
    }

    [Fact]
    public void GenerateToken_AccessToken_ShouldExpireIn60Minutes()
    {
        // Arrange
        var account = CreateValidAccount();
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        var expectedExpiration = beforeGeneration.AddMinutes(60);
        token.ValidTo.Should().BeCloseTo(expectedExpiration, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void GenerateToken_RefreshToken_ShouldBeBase64String()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result = _service.GenerateToken(account);

        // Assert
        var action = () => Convert.FromBase64String(result.RefreshToken);
        action.Should().NotThrow();
    }

    [Fact]
    public void GenerateToken_CalledTwice_ShouldReturnDifferentTokens()
    {
        // Arrange
        var account = CreateValidAccount();

        // Act
        var result1 = _service.GenerateToken(account);
        var result2 = _service.GenerateToken(account);

        // Assert
        result1.AccessToken.Should().NotBe(result2.AccessToken);
        result1.RefreshToken.Should().NotBe(result2.RefreshToken);
    }

    #endregion

    #region ValidateToken Tests

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnClaimsPrincipal()
    {
        // Arrange
        var account = CreateValidAccount();
        var tokenResponse = _service.GenerateToken(account);

        // Act
        var result = _service.ValidateToken(tokenResponse.AccessToken);

        // Assert
        result.Should().NotBeNull();
        result!.Identity.Should().NotBeNull();
        result.Identity!.IsAuthenticated.Should().BeTrue();
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldContainCorrectClaims()
    {
        // Arrange
        var account = CreateValidAccount();
        var tokenResponse = _service.GenerateToken(account);

        // Act
        var result = _service.ValidateToken(tokenResponse.AccessToken);

        // Assert
        result.Should().NotBeNull();
        result!.FindFirst(ClaimTypes.NameIdentifier)?.Value.Should().Be(account.AccountId.ToString());
        result.FindFirst(JwtTokenService.AccountNumberClaimType)?.Value.Should().Be(account.AccountNumber.Value);
        result.FindFirst(JwtTokenService.NameClaimType)?.Value.Should().Be(account.Name);
    }

    [Fact]
    public void ValidateToken_WithNullToken_ShouldReturnNull()
    {
        // Act
        var result = _service.ValidateToken(null!);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithEmptyToken_ShouldReturnNull()
    {
        // Act
        var result = _service.ValidateToken("");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithWhitespaceToken_ShouldReturnNull()
    {
        // Act
        var result = _service.ValidateToken("   ");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnNull()
    {
        // Act
        var result = _service.ValidateToken("invalid.token.here");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithMalformedToken_ShouldReturnNull()
    {
        // Act
        var result = _service.ValidateToken("not-a-jwt-token");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithTokenFromDifferentSecret_ShouldReturnNull()
    {
        // Arrange
        var differentSettings = new JwtSettings
        {
            Secret = "DifferentSecretKeyThatIsAtLeast32Characters!",
            Issuer = _validSettings.Issuer,
            Audience = _validSettings.Audience,
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);
        var account = CreateValidAccount();
        var tokenResponse = differentService.GenerateToken(account);

        // Act
        var result = _service.ValidateToken(tokenResponse.AccessToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithTokenFromDifferentIssuer_ShouldReturnNull()
    {
        // Arrange
        var differentSettings = new JwtSettings
        {
            Secret = _validSettings.Secret,
            Issuer = "DifferentIssuer",
            Audience = _validSettings.Audience,
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);
        var account = CreateValidAccount();
        var tokenResponse = differentService.GenerateToken(account);

        // Act
        var result = _service.ValidateToken(tokenResponse.AccessToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_WithTokenFromDifferentAudience_ShouldReturnNull()
    {
        // Arrange
        var differentSettings = new JwtSettings
        {
            Secret = _validSettings.Secret,
            Issuer = _validSettings.Issuer,
            Audience = "DifferentAudience",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 3
        };
        var differentService = new JwtTokenService(differentSettings);
        var account = CreateValidAccount();
        var tokenResponse = differentService.GenerateToken(account);

        // Act
        var result = _service.ValidateToken(tokenResponse.AccessToken);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region RefreshToken Tests

    [Fact]
    public void RefreshToken_WithValidRefreshToken_ShouldReturnNewTokens()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalTokens = _service.GenerateToken(account);

        // Act
        var result = _service.RefreshToken(originalTokens.RefreshToken);

        // Assert
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.TokenType.Should().Be("Bearer");
        result.ExpiresIn.Should().Be(60 * 60);
    }

    [Fact]
    public void RefreshToken_WithValidRefreshToken_ShouldReturnDifferentTokens()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalTokens = _service.GenerateToken(account);

        // Act
        var result = _service.RefreshToken(originalTokens.RefreshToken);

        // Assert
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBe(originalTokens.AccessToken);
        result.RefreshToken.Should().NotBe(originalTokens.RefreshToken);
    }

    [Fact]
    public void RefreshToken_NewAccessToken_ShouldContainSameClaims()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalTokens = _service.GenerateToken(account);

        // Act
        var result = _service.RefreshToken(originalTokens.RefreshToken);

        // Assert
        result.Should().NotBeNull();
        var handler = new JwtSecurityTokenHandler();
        var newToken = handler.ReadJwtToken(result!.AccessToken);

        newToken.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == account.AccountId.ToString());
        newToken.Claims.Should().Contain(c => c.Type == JwtTokenService.AccountNumberClaimType && c.Value == account.AccountNumber.Value);
        newToken.Claims.Should().Contain(c => c.Type == JwtTokenService.NameClaimType && c.Value == account.Name);
    }

    [Fact]
    public void RefreshToken_WithNullToken_ShouldReturnNull()
    {
        // Act
        var result = _service.RefreshToken(null!);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_WithEmptyToken_ShouldReturnNull()
    {
        // Act
        var result = _service.RefreshToken("");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_WithWhitespaceToken_ShouldReturnNull()
    {
        // Act
        var result = _service.RefreshToken("   ");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_WithInvalidToken_ShouldReturnNull()
    {
        // Act
        var result = _service.RefreshToken("invalid-refresh-token");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_UsedTwice_ShouldFailOnSecondUse()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalTokens = _service.GenerateToken(account);

        // Act
        var firstRefresh = _service.RefreshToken(originalTokens.RefreshToken);
        var secondRefresh = _service.RefreshToken(originalTokens.RefreshToken);

        // Assert
        firstRefresh.Should().NotBeNull();
        secondRefresh.Should().BeNull("refresh tokens should be single-use");
    }

    [Fact]
    public void RefreshToken_ChainedRefresh_ShouldWork()
    {
        // Arrange
        var account = CreateValidAccount();
        var originalTokens = _service.GenerateToken(account);

        // Act
        var firstRefresh = _service.RefreshToken(originalTokens.RefreshToken);
        var secondRefresh = _service.RefreshToken(firstRefresh!.RefreshToken);

        // Assert
        firstRefresh.Should().NotBeNull();
        secondRefresh.Should().NotBeNull();
        secondRefresh!.AccessToken.Should().NotBe(firstRefresh.AccessToken);
    }

    #endregion

    #region JwtSettings Tests

    [Fact]
    public void JwtSettings_DefaultValues_ShouldBeCorrect()
    {
        // Act
        var settings = new JwtSettings();

        // Assert
        settings.AccessTokenExpirationMinutes.Should().Be(60);
        settings.RefreshTokenExpirationDays.Should().Be(3);
    }

    #endregion

    #region TokenResponse Tests

    [Fact]
    public void TokenResponse_DefaultTokenType_ShouldBeBearer()
    {
        // Act
        var response = new TokenResponse();

        // Assert
        response.TokenType.Should().Be("Bearer");
    }

    #endregion
}
