using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.Transfer.API.Application.Commands;

/// <summary>
/// Command to create a new transfer between accounts.
/// </summary>
public record CreateTransferCommand(
    Guid SourceAccountId,
    string DestinationAccountNumber,
    decimal Amount,
    string RequestId,
    string? Description) : ICommand<CreateTransferResult>;

/// <summary>
/// Result of a successful transfer creation.
/// </summary>
public record CreateTransferResult(
    int Id,
    Guid TransferId,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    decimal TotalAmount,
    string Status,
    DateTime TransferDate);
