using BankMore.Services.Transfer.Domain.Aggregates;
using BankMore.Services.Transfer.Domain.Events;
using BankMore.Services.Transfer.Domain.Repositories;
using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Services.Transfer.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.Transfer.API.Application.Commands;

/// <summary>
/// Handler for CreateTransferCommand that orchestrates the transfer process.
/// </summary>
public class CreateTransferCommandHandler : ICommandHandler<CreateTransferCommand, CreateTransferResult>
{
    private readonly ITransferRepository _transferRepository;
    private readonly ICurrentAccountClient _accountClient;
    private readonly IFeeCalculator _feeCalculator;
    private readonly ITransferEventPublisher _eventPublisher;
    private readonly ILogger<CreateTransferCommandHandler> _logger;

    public CreateTransferCommandHandler(
        ITransferRepository transferRepository,
        ICurrentAccountClient accountClient,
        IFeeCalculator feeCalculator,
        ITransferEventPublisher eventPublisher,
        ILogger<CreateTransferCommandHandler> logger)
    {
        _transferRepository = transferRepository;
        _accountClient = accountClient;
        _feeCalculator = feeCalculator;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<CreateTransferResult> HandleAsync(CreateTransferCommand command, CancellationToken ct = default)
    {
        // Check idempotency - return existing transfer if already processed
        var existingTransfer = await _transferRepository.GetByRequestIdAsync(command.RequestId, ct);
        if (existingTransfer != null)
        {
            return MapToResult(existingTransfer);
        }

        // 1. Validate source account exists and is active
        var sourceAccount = await _accountClient.GetAccountByIdAsync(command.SourceAccountId, ct);
        if (sourceAccount == null)
            throw new DomainException("INVALID_ACCOUNT", "Source account not found");
        if (!sourceAccount.IsActive)
            throw new DomainException("INACTIVE_ACCOUNT", "Source account is inactive");

        // 2. Validate destination account exists and is active
        var destAccount = await _accountClient.GetAccountByNumberAsync(command.DestinationAccountNumber, ct);
        if (destAccount == null)
            throw new DomainException("INVALID_ACCOUNT", "Destination account not found");
        if (!destAccount.IsActive)
            throw new DomainException("INACTIVE_ACCOUNT", "Destination account is inactive");

        // 3. Calculate fee
        var transferAmount = Money.Create(command.Amount);
        var fee = _feeCalculator.Calculate(transferAmount);
        var totalAmount = transferAmount.Add(fee);

        // 4. Check sufficient funds
        var balance = await _accountClient.GetBalanceAsync(command.SourceAccountId, ct);
        if (balance < totalAmount.Amount)
            throw new DomainException("INSUFFICIENT_FUNDS", "Insufficient funds for transfer");

        // 5. Create transfer entity
        var transfer = Domain.Aggregates.Transfer.Create(
            command.SourceAccountId,
            sourceAccount.AccountNumber,
            command.DestinationAccountNumber,
            transferAmount,
            fee,
            command.RequestId,
            command.Description);

        // 6. Execute debit on source account
        var debitRequestId = $"{command.RequestId}-debit";
        var debitSuccess = await _accountClient.DebitAccountAsync(
            command.SourceAccountId, totalAmount.Amount, debitRequestId, ct);

        if (!debitSuccess)
        {
            transfer.MarkAsFailed();
            await _transferRepository.AddAsync(transfer, ct);
            throw new DomainException("DEBIT_FAILED", "Failed to debit source account");
        }

        // 7. Execute credit on destination account
        var creditRequestId = $"{command.RequestId}-credit";
        var creditSuccess = await _accountClient.CreditAccountAsync(
            command.DestinationAccountNumber, command.Amount, creditRequestId, ct);

        if (!creditSuccess)
        {
            // Rollback - credit back the source account
            _logger.LogWarning("Credit failed, rolling back debit for transfer {RequestId}", command.RequestId);
            var rollbackRequestId = $"{command.RequestId}-rollback";
            await _accountClient.CreditAccountAsync(
                sourceAccount.AccountNumber, totalAmount.Amount, rollbackRequestId, ct);
            
            transfer.MarkAsRolledBack();
            await _transferRepository.AddAsync(transfer, ct);
            throw new DomainException("CREDIT_FAILED", "Failed to credit destination account, transfer rolled back");
        }

        // 8. Mark as completed and persist
        transfer.MarkAsCompleted();
        await _transferRepository.AddAsync(transfer, ct);

        // 9. Publish event (fire and forget - don't fail transfer if publishing fails)
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        if (completedEvent != null)
        {
            await _eventPublisher.PublishTransferCompletedAsync(completedEvent, ct);
        }

        return MapToResult(transfer);
    }

    private static CreateTransferResult MapToResult(Domain.Aggregates.Transfer transfer)
    {
        return new CreateTransferResult(
            transfer.Id,
            transfer.TransferId,
            transfer.SourceAccountNumber,
            transfer.DestinationAccountNumber,
            transfer.Amount.Amount,
            transfer.Fee.Amount,
            transfer.TotalAmount.Amount,
            transfer.Status.ToString(),
            transfer.TransferDate);
    }
}
