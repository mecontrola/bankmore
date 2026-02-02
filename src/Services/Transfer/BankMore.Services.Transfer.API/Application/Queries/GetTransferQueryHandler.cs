using BankMore.Services.Transfer.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.Transfer.API.Application.Queries;

/// <summary>
/// Handler for GetTransferQuery using Dapper for optimized reads.
/// </summary>
public class GetTransferQueryHandler : IQueryHandler<GetTransferQuery, GetTransferResult?>
{
    private readonly ITransferReadRepository _readRepository;

    public GetTransferQueryHandler(ITransferReadRepository readRepository)
    {
        _readRepository = readRepository;
    }

    public async Task<GetTransferResult?> HandleAsync(GetTransferQuery query, CancellationToken ct = default)
    {
        var transfer = await _readRepository.GetByIdAsync(query.Id, ct);
        
        if (transfer == null)
            return null;

        return new GetTransferResult(
            transfer.Id,
            transfer.TransferId,
            transfer.SourceAccountNumber,
            transfer.DestinationAccountNumber,
            transfer.Amount,
            transfer.Fee,
            transfer.TotalAmount,
            transfer.Status,
            transfer.TransferDate);
    }
}
