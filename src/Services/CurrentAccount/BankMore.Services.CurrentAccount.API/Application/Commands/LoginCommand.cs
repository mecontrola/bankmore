using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Command to authenticate a user and generate JWT tokens.
/// </summary>
/// <param name="Document">The CPF document (11 digits) of the account holder.</param>
/// <param name="Password">The plain text password for authentication.</param>
/// <remarks>
/// Requirements: 5.1 - Generate JWT access token valid for 60 minutes
/// Requirements: 5.2 - Generate refresh token valid for 3 days
/// Requirements: 5.4 - Return USER_UNAUTHORIZED error on invalid password
/// Requirements: 5.6 - Verify passwords using constant-time comparison
/// </remarks>
public record LoginCommand(string Document, string Password) : ICommand<LoginResult>;
