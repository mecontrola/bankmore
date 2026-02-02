using BankMore.Services.Fee.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.Fee.API.Application.Queries;

/// <summary>
/// Handler for GetFeeQuery.
/// </summary>
public class GetFeeQueryHandler : IQueryHandler<GetFeeQuery, GetFeeResult?>
{
    private readonly IFeeReadRepository _readRepository;

    public GetFeeQueryHandler(IFeeReadRepository readRepository)
    {
        _readRepository = readRepository;
    }

    public async Task<GetFeeResult?> HandleAsync(GetFeeQuery query, CancellationToken ct = default)
    {
        var result = await _readRepository.GetByTransferIdAsync(query.TransferId, ct);
        
        if (result == null)
            return null;

        return new GetFeeResult(
            result.TransferId,
            result.AccountId,
            result.FeeAmount,
            result.FeeDate,
            result.Description);
    }
}
