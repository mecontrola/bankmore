using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.Transfer.API.Application.Queries;

/// <summary>
/// Query to get a transfer by its ID.
/// </summary>
public record GetTransferQuery(int Id) : IQuery<GetTransferResult?>;

/// <summary>
/// Result of a transfer query.
/// </summary>
public record GetTransferResult(
    int Id,
    Guid TransferId,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    decimal TotalAmount,
    string Status,
    DateTime TransferDate);
