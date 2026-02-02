using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.Fee.API.Application.Queries;

/// <summary>
/// Query to get fee details by transfer ID.
/// </summary>
public record GetFeeQuery(Guid TransferId) : IQuery<GetFeeResult?>;

/// <summary>
/// Result of GetFeeQuery.
/// </summary>
public record GetFeeResult(
    Guid TransferId,
    Guid AccountId,
    decimal FeeAmount,
    DateTime FeeDate,
    string Description);
