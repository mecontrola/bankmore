namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// DTO for TransferCompletedEvent consumed from Kafka.
/// </summary>
public record TransferCompletedEvent(
    Guid TransferId,
    Guid SourceAccountId,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    DateTime CompletedAt);
