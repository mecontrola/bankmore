using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Command to create a new current account.
/// </summary>
/// <param name="Document">The CPF document (11 digits) of the account holder.</param>
/// <param name="Name">The name of the account holder.</param>
/// <param name="Password">The plain text password for authentication.</param>
/// <param name="IpAddress">The IP address from which the request originated (for consent recording).</param>
public record CreateAccountCommand(string Document, string Name, string Password, string IpAddress) : ICommand<CreateAccountResult>;
