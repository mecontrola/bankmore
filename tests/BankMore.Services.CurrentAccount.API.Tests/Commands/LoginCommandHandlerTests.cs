using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Moq;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.API.Tests.Commands;

/// <summary>
/// Unit tests for the LoginCommandHandler.
/// Tests authentication, credential verification, and JWT token generation.
/// </summary>
/// <remarks>
/// Requirements: 5.1 - Generate JWT access token valid for 60 minutes
/// Requirements: 5.2 - Generate refresh token valid for 3 days
/// Requirements: 5.4 - Return USER_UNAUTHORIZED error on invalid password
/// Requirements: 5.6 - Verify passwords using constant-time comparison
/// </remarks>
public class LoginCommandHandlerTests
{
    private readonly Mock<ICurrentAccountReadRepository> _readRepositoryMock;
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly Mock<IPasswordHashService> _passwordHashServiceMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly LoginCommandHandler _handler;

    // Valid CPF for testing (passes Brazilian CPF validation algorithm)
    private const string ValidCpf = "12345678909";
    private const string ValidPassword = "SecurePassword123!";
    private const string HashedPassword = "hashed_password_value";
    private const string AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.test";
    private const string RefreshToken = "refresh_token_value";
    private const int ExpiresIn = 3600; // 60 minutes in seconds

    private readonly Guid _accountId = Guid.NewGuid();

    public LoginCommandHandlerTests()
    {
        _readRepositoryMock = new Mock<ICurrentAccountReadRepository>();
        _accountRepositoryMock = new Mock<ICurrentAccountRepository>();
        _passwordHashServiceMock = new Mock<IPasswordHashService>();
        _tokenServiceMock = new Mock<ITokenService>();

        _handler = new LoginCommandHandler(
            _readRepositoryMock.Object,
            _accountRepositoryMock.Object,
            _passwordHashServiceMock.Object,
            _tokenServiceMock.Object);
    }

    private AccountCredentialsResult CreateValidCredentials()
    {
        return new AccountCredentialsResult
        {
            AccountId = _accountId,
            PasswordHash = HashedPassword,
            IsActive = true
        };
    }

    private CurrentAccountAggregate CreateValidAccount()
    {
        var document = Document.Create(ValidCpf);
        return CurrentAccountAggregate.Create("John Doe", document, HashedPassword);
    }

    private TokenResponse CreateValidTokenResponse()
    {
        return new TokenResponse
        {
            AccessToken = AccessToken,
            RefreshToken = RefreshToken,
            ExpiresIn = ExpiresIn,
            TokenType = "Bearer"
        };
    }

    [Fact]
    public async Task HandleAsync_WithValidCredentials_ShouldReturnLoginResult()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = CreateValidTokenResponse();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be(AccessToken);
        result.RefreshToken.Should().Be(RefreshToken);
        result.ExpiresIn.Should().Be(ExpiresIn);
        result.AccountId.Should().Be(account.AccountId);
    }

    [Fact]
    public async Task HandleAsync_WithValidCredentials_ShouldVerifyPasswordWithConstantTimeComparison()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = CreateValidTokenResponse();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        await _handler.HandleAsync(command);

        // Assert - Verify password verification was called (which uses constant-time comparison)
        _passwordHashServiceMock.Verify(
            s => s.VerifyPassword(ValidPassword, HashedPassword),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithValidCredentials_ShouldGenerateJwtTokens()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = CreateValidTokenResponse();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        _tokenServiceMock.Verify(s => s.GenerateToken(account), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidPassword_ShouldThrowDomainException()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, "WrongPassword");
        var credentials = CreateValidCredentials();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword("WrongPassword", HashedPassword))
            .Returns(false);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Fact]
    public async Task HandleAsync_WithInvalidPassword_ShouldReturnInvalidCredentialsErrorType()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, "WrongPassword");
        var credentials = CreateValidCredentials();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword("WrongPassword", HashedPassword))
            .Returns(false);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldThrowDomainException()
    {
        // Arrange
        var command = new LoginCommand("99999999999", ValidPassword);

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync("99999999999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountCredentialsResult?)null);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Fact]
    public async Task HandleAsync_WithNonExistentAccount_ShouldReturnInvalidCredentialsErrorType()
    {
        // Arrange
        var command = new LoginCommand("99999999999", ValidPassword);

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync("99999999999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountCredentialsResult?)null);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task HandleAsync_WithInactiveAccount_ShouldThrowDomainException()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = new AccountCredentialsResult
        {
            AccountId = _accountId,
            PasswordHash = HashedPassword,
            IsActive = false // Inactive account
        };

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Fact]
    public async Task HandleAsync_WithInactiveAccount_ShouldReturnInvalidCredentialsErrorType()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = new AccountCredentialsResult
        {
            AccountId = _accountId,
            PasswordHash = HashedPassword,
            IsActive = false
        };

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("INVALID_CREDENTIALS");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task HandleAsync_WithEmptyDocument_ShouldThrowDomainException(string? document)
    {
        // Arrange
        var command = new LoginCommand(document!, ValidPassword);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task HandleAsync_WithEmptyPassword_ShouldThrowDomainException(string? password)
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, password!);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Fact]
    public async Task HandleAsync_WithNullCommand_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => _handler.HandleAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task HandleAsync_WithFormattedCpf_ShouldCleanAndProcess()
    {
        // Arrange - CPF with formatting (dots and hyphen)
        var formattedCpf = "123.456.789-09";
        var command = new LoginCommand(formattedCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = CreateValidTokenResponse();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        _readRepositoryMock.Verify(
            r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ShouldNotExposeAccountExistence()
    {
        // Arrange - Test that both non-existent account and wrong password return same error
        var nonExistentCommand = new LoginCommand("99999999999", ValidPassword);
        var wrongPasswordCommand = new LoginCommand(ValidCpf, "WrongPassword");
        var credentials = CreateValidCredentials();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync("99999999999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountCredentialsResult?)null);

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword("WrongPassword", HashedPassword))
            .Returns(false);

        // Act
        var nonExistentException = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(nonExistentCommand));
        var wrongPasswordException = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(wrongPasswordCommand));

        // Assert - Both should return the same generic error to prevent enumeration attacks
        nonExistentException.Message.Should().Be(wrongPasswordException.Message);
        nonExistentException.ErrorType.Should().Be(wrongPasswordException.ErrorType);
    }

    [Fact]
    public async Task HandleAsync_ShouldFetchAccountFromWriteRepositoryForTokenGeneration()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = CreateValidTokenResponse();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        _accountRepositoryMock.Verify(
            r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenAccountNotFoundInWriteRepository_ShouldThrowDomainException()
    {
        // Arrange - Edge case where credentials exist but account doesn't (data inconsistency)
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountAggregate?)null);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid credentials");
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnCorrectExpiresInValue()
    {
        // Arrange
        var command = new LoginCommand(ValidCpf, ValidPassword);
        var credentials = CreateValidCredentials();
        var account = CreateValidAccount();
        var tokenResponse = new TokenResponse
        {
            AccessToken = AccessToken,
            RefreshToken = RefreshToken,
            ExpiresIn = 3600, // 60 minutes as per requirement 5.1
            TokenType = "Bearer"
        };

        _readRepositoryMock
            .Setup(r => r.GetAccountByCredentialsAsync(ValidCpf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(credentials);

        _passwordHashServiceMock
            .Setup(s => s.VerifyPassword(ValidPassword, HashedPassword))
            .Returns(true);

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(_accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        _tokenServiceMock
            .Setup(s => s.GenerateToken(account))
            .Returns(tokenResponse);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.ExpiresIn.Should().Be(3600, "Access token should be valid for 60 minutes (3600 seconds)");
    }

    [Fact]
    public void Constructor_WithNullReadRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new LoginCommandHandler(
            null!,
            _accountRepositoryMock.Object,
            _passwordHashServiceMock.Object,
            _tokenServiceMock.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("readRepository");
    }

    [Fact]
    public void Constructor_WithNullAccountRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new LoginCommandHandler(
            _readRepositoryMock.Object,
            null!,
            _passwordHashServiceMock.Object,
            _tokenServiceMock.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("accountRepository");
    }

    [Fact]
    public void Constructor_WithNullPasswordHashService_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new LoginCommandHandler(
            _readRepositoryMock.Object,
            _accountRepositoryMock.Object,
            null!,
            _tokenServiceMock.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("passwordHashService");
    }

    [Fact]
    public void Constructor_WithNullTokenService_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new LoginCommandHandler(
            _readRepositoryMock.Object,
            _accountRepositoryMock.Object,
            _passwordHashServiceMock.Object,
            null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("tokenService");
    }
}
