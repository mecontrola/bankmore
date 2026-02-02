using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Handler for the LoginCommand.
/// Authenticates users by verifying credentials and generates JWT tokens on success.
/// </summary>
/// <remarks>
/// Requirements: 5.1 - Generate JWT access token valid for 60 minutes
/// Requirements: 5.2 - Generate refresh token valid for 3 days
/// Requirements: 5.4 - Return USER_UNAUTHORIZED error on invalid password
/// Requirements: 5.6 - Verify passwords using constant-time comparison
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="LoginCommandHandler"/> class.
/// </remarks>
/// <param name="readRepository">The read repository for fetching account credentials.</param>
/// <param name="accountRepository">The write repository for fetching full account details.</param>
/// <param name="passwordHashService">The service for password verification.</param>
/// <param name="tokenService">The service for JWT token generation.</param>
public class LoginCommandHandler(
    ICurrentAccountReadRepository readRepository,
    ICurrentAccountRepository accountRepository,
    IPasswordHashService passwordHashService,
    ITokenService tokenService) : ICommandHandler<LoginCommand, LoginResult>
{
    private readonly ICurrentAccountReadRepository _readRepository = readRepository ?? throw new ArgumentNullException(nameof(readRepository));
    private readonly ICurrentAccountRepository _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
    private readonly IPasswordHashService _passwordHashService = passwordHashService ?? throw new ArgumentNullException(nameof(passwordHashService));
    private readonly ITokenService _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));

    /// <summary>
    /// Handles the login command by verifying credentials and generating JWT tokens.
    /// </summary>
    /// <param name="command">The command containing login credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result containing JWT tokens and account information.</returns>
    /// <exception cref="DomainException">Thrown when credentials are invalid or account is inactive.</exception>
    public async Task<LoginResult> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Document))
        {
            throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");
        }

        if (string.IsNullOrWhiteSpace(command.Password))
        {
            throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");
        }

        // Clean the document (remove formatting)
        var cleanedDocument = new string([.. command.Document.Where(char.IsDigit)]);

        // Fetch account credentials using read repository (optimized query)
        var credentials = await _readRepository.GetAccountByCredentialsAsync(cleanedDocument, cancellationToken)
                       ?? throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");

        // Check if account is active
        if (!credentials.IsActive)
        {
            throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");
        }

        // Verify password using constant-time comparison (prevents timing attacks)
        var isPasswordValid = _passwordHashService.VerifyPassword(command.Password, credentials.PasswordHash);
        if (!isPasswordValid)
        {
            throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");
        }

        // Fetch full account details for token generation
        var account = await _accountRepository.GetByIdAsync(credentials.AccountId, cancellationToken)
                   ?? throw new DomainException("Invalid credentials", "INVALID_CREDENTIALS");

        // Generate JWT tokens
        var tokenResponse = _tokenService.GenerateToken(account);

        return new(tokenResponse.AccessToken, tokenResponse.RefreshToken, tokenResponse.ExpiresIn, account.AccountId);
    }
}
